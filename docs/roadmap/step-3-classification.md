# Step 3 — File classification

## Goal

Every catalog entry gets classified: which vendor, which data type, which reader/extractors could handle it. Unknowns are first-class citizens, permanently visible in the UI.

## Design

- **Port the legacy classifiers** (61 of them, covering Polar ProTrainer/Flow, RunGPS, GPSies, KML/GPX, Fitbit/Google, TheFipsterApp, Withings, Strava, Garmin, Google Timeline) and the `FileProbe` mechanism from `legacy/harvester/` — they worked well and move nearly as-is behind the new detector interface.
- **Classification is separate from parsing** so it runs cheaply over everything and can be re-run independently.
- A detector looks at cheap signals (path, extension, magic bytes, header peek) and proposes `(vendor, dataType, candidate readers)` with a confidence. Zero or more proposals per entry; ambiguous or unknown entries are flagged.
- **Versioned**: classifiers carry a version; classification results are stored with `(classifierId, version)` provenance. Bumping a classifier re-queues only its work via the step 2 staleness mechanic.
- Runs as jobs: one classification unit per catalog entry.

## UI

- **Coverage matrix** (successor of the legacy `/filehandler` page): sources × classifier/reader availability, so gaps are always apparent.
- **Unknown/unclassified queue**: every entry without a confident classification, browsable — this is where deferred formats (e.g. Withings EKG) surface and wait.
- Catalog browser gains classification filters.

## Tasks

- [x] Detector interface + DI discovery + version registry
- [x] Port `FileProbe` and the 61 classifiers; keep their behavior (verified against the seed corpus in `testdata/`)
- [x] Classification job kind + result storage with provenance
- [x] Coverage matrix page, unknown queue page, catalog filters
- [x] Port/extend the legacy classify round-trip tests

## Done criterion

Classify the **full real corpus (~15 GB uncompressed)** via the job engine. Every entry is either confidently classified or visible in the unknown queue; results for the seed corpus match the legacy prototype's classifications; re-running after a classifier version bump reclassifies only that classifier's entries.

## Out of scope

- Extraction of any data (step 4). Classification only tags.

## Result

Built and green against the seed corpus; **the done criterion is not met yet** — the full ~15 GB run
is a thing only the real corpus can prove, and the step stays ☐ in the roadmap until it has been
done.

**Schema** — two tables rather than one. `catalog_classifications` holds one row per catalog entry,
keyed by the entry's own hash, and answers "what is this file" for the catalog browser and the
queues: confidence, winning source, timestamp, span, match count, and the fingerprint of the
classifier set that decided it. `classification_matches` holds one row per classifier that claimed
the entry, keyed by `(Hash, ClassifierId)` and carrying `ClassifierVersion`. The split is what makes
the spec's per-component invalidation possible: a single version column on the entry could only ever
say "all of it", whereas a version per claim says which classifier moved. Enums persist as their
**names** throughout, as `jobs.State` does. Timestamps are `timestamp without time zone` on purpose
— they are wall-clock readings of what a vendor wrote, with no zone to speak of, and storing them as
instants here would mean inventing an offset for step 6 to undo.

**Probe once, decide many** — `FileProbe` reads a bounded 4 KiB head per entry and exposes it as
bytes, text, lines, flattened JSON property names and values, and XML element/attribute names; all
61 classifiers read from that one object. Content-addressed storage means a blob can arrive under
many paths, so the probe carries **every** `PathInArchive` the entry was filed under, ordered, and
`HasPathSegment` asks all of them — a path-reading classifier cannot be made to depend on which
occurrence a query happened to return first.

**Confidence is derived, not invented** — zero matches is `Unknown`, one is `Confident`, more than
one is `Ambiguous`. The prototype had no per-classifier score and nothing was fabricated to fill the
field; the ambiguity it does produce is a result worth showing rather than an error, and the unknown
queue shows it.

**Verdicts instead of exceptions** — the prototype signalled "not mine" by throwing. Here a
classifier returns `ClassifierVerdict.Match(...)` or `.Reject(reason)`, the engine runs the whole set
without short-circuiting, and a classifier that throws anyway is contained as a rejection carrying
its message. That is what lets the diagnosis drawer show every classifier's answer for one file,
which is the only practical way to work out why something landed in the unknown queue.

**Job** — kind `classify`, one unit per catalog entry keyed by the content hash. Idempotent, which
startup recovery requires: it reads a blob that never changes and replaces the entry's
classification outright, in one transaction (delete the entry's matches, upsert the summary, insert
the new matches). A catalogued hash with no bytes behind it **fails the unit** instead of being filed
as unknown — a storage fault parks on the jobs page with a readable error rather than disappearing
into a queue nobody re-reads.

**Pipeline** — unpacking queues classification for its package's entries on the way out, so an
import is not left half-processed until someone notices. Queued, not classified inline, so one
enormous package does not hold a worker for the length of both jobs and a classification failure is
its own retryable unit. Catalog-scale queueing goes through a new `EnqueueManyAsync`: one
`INSERT … ON CONFLICT` per 5 000 keys, with the batch deduplicated because Postgres refuses to touch
the same row twice in one statement.

**A dependency cycle in step 2's registry, and the fix** — making a handler queue its successor
closed a loop the container refuses to build: `JobRegistry` constructed every `IJobHandler` to read
three constants off it, `UnpackJobHandler` now takes the classification scheduler, the scheduler
takes `IJobQueue`, and the queue takes the registry. The registry is now fed `JobComponent` values
instead of handlers, and `IJobComponentSource` lets a handler type declare its identity statically
so registration can hand that identity over without constructing anything. Every later stage that
queues its successor would have hit the same wall, so it is fixed in the engine rather than worked
around here.

**Staleness** — step 2 left the sweep to this step; it is in two parts. For each classifier id
stored on a match row, the matches whose `ClassifierVersion` differs from the registry's are marked
stale — one statement per classifier with a trivial predicate, at most sixty of them and in practice
one or two, because only a classifier that moved has anything to sweep. A de-registered classifier
sweeps all of its claims, since nothing can reproduce them. Separately, every entry the set did
**not** confidently claim is swept whenever the set's fingerprint changes; those entries carry no
match row, so nothing else would ever re-queue them, and this is how a newly written classifier
reaches the files that were waiting in the unknown queue for it. Invalidation only touches units in
`Succeeded` or `Failed` — a `Running` row belongs to the worker holding it. `Stale` is now
**claimable** alongside `Pending` rather than merely recovered at startup; a reclassification that
took effect at the next restart would be a strange thing to call self-healing.

The set fingerprint is 16 hex characters of a SHA-256 over the ordered `id:version` pairs, so "the
set changed" is one comparison on an indexed column rather than a join against the registry.

**UI** — `/coverage` is the successor of the legacy `/filehandler`: every `DataSource` against the
classifier that claims it and the entries it has claimed, with first and last timestamp, a gaps-only
switch, totals chips, per-source links into the catalog, and the two buttons that drive the engine
by hand — classify what is pending, or re-queue everything. `/unknown` is the permanent queue:
not-confident, unknown, ambiguous and never-classified are four filters over the same server-paged
table, and a row opens a drawer showing the entry's paths, the head of its bytes, and what each
classifier made of it. The catalog browser gained a classification column and filters by state and
by source. The jobs page gained a kind filter and a `Stale` chip, which only became worth having
once a second kind existed.

**Deviations from the prototype**, each commented where it happens: return-value verdicts as above;
wall-clock timestamps pinned to `DateTimeKind.Unspecified`, which fixes parsing that silently
depended on the machine's zone; invariant-culture date parsing before the ambient culture;
case-insensitive JSON property matching, because the same field is capitalised differently across
releases of a format; BOM-tolerant CSV header comparison and a BOM retry for XML, without which KML
did not classify at all; `StartsWith` plus `TryParseExact` in place of `Substring(0, 4)` in the Polar
ProTrainer HRM classifier, which threw on a short line; and a GPX/KML track in a folder that carries
no date is still claimed, with a null timestamp, rather than rejected.

Verified by the test suite, which now stands at 366 unit and 93 integration tests. The unit side
includes one hand-written minimal sample per source — all 61, each claimed by exactly one
classifier, with its expected span and timestamp — and a run over the real exports in `testdata/`:
thirteen Polar Flow activity exports spanning 2014 to 2024 each classify to the day named in their
own file name, the three TheFipster files classify to their sources, and no seed file is claimed
twice.

`testdata/` is gitignored, because it holds real exports of real health data. So the seed-corpus
tests are a **local** check: they are skipped where the corpus is absent, which is every clone and
CI, and only the hand-written corpus runs everywhere. With the corpus that is 366 cases; without
it the three seed tests collapse into three skips and the other 349 run. Skipping is the honest
outcome — the check did not happen there — and the first shape of this failed instead, which is a
test saying "wrong" about something it never looked at.

The integration suite covers the job end to end through a real import, the schema's own guarantees (one verdict per entry,
one claim per classifier, cascade, enum names, unshifted timestamps), and the sweep: a version bump
marks that classifier's entries and the unrecognised ones stale, leaves another classifier's
confident entry alone, never touches a running unit, and the stale unit is picked up without a
restart.

**Known limits:** the full-corpus run. An entry that is confidently claimed today and would become
*ambiguous* under a new classifier is not swept — its own classifier did not move and its fingerprint
check is skipped because it is confident — so a newly added classifier that overlaps an existing one
needs the "reclassify everything" button; the alternative is sweeping the whole catalog on every set
change. The coverage matrix's extractor column is empty until step 4 fills it. Classification sees
only the first 4 KiB of a file, so a format whose only signal lies deeper cannot be detected without
raising that bound. There is no per-classifier confidence score, and the unknown queue's diagnosis
re-probes the blob on demand rather than storing every rejection.
