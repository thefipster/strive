using System.Text;
using AwesomeAssertions;
using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.UnitTests.Classification;

public class FileProbeTests
{
    [Fact]
    public void Reads_lines_out_of_text_content()
    {
        var probe = Probe("timestamp,steps\n2014-10-27,8123\n");

        probe.IsText.Should().BeTrue();
        probe.Lines.Should().BeEquivalentTo(["timestamp,steps", "2014-10-27,8123"]);
        probe.TakeLines(2).Should().HaveCount(2);
    }

    [Fact]
    public void Reports_fewer_lines_than_asked_for_as_nothing()
    {
        // Which is what makes "a header with no data row" a non-match across the whole CSV family
        // rather than a claim on a vendor's empty export.
        Probe("timestamp,steps\n").TakeLines(2).Should().BeNull();
    }

    [Fact]
    public void A_null_byte_makes_the_content_binary()
    {
        var probe = new FileProbe("hash", new byte[] { 0x50, 0x4B, 0x03, 0x04, 0x00 }, []);

        probe.IsText.Should().BeFalse();
        probe.Text.Should().BeNull();
        probe.Lines.Should().BeNull();
        probe.JsonValues.Should().BeNull();
        probe.XmlTags.Should().BeNull();
    }

    [Fact]
    public void Empty_content_is_not_text()
    {
        Probe(string.Empty).IsText.Should().BeFalse();
    }

    [Fact]
    public void Reads_scalar_json_properties_by_name()
    {
        var probe = Probe("""{"date":"2014-10-27","steps":8123,"synced":true,"note":null}""");

        probe.JsonValues.Should().NotBeNull();
        probe.JsonValues!["date"].Should().Be("2014-10-27");
        probe.JsonValues["steps"].Should().Be("8123");
        probe.JsonValues["synced"].Should().Be("true");
        probe.JsonValues["note"].Should().Be("null");
    }

    [Fact]
    public void Reports_objects_and_arrays_as_present_without_a_value()
    {
        // The distinction JsonTags exists for: a classifier keying on a nested property can see
        // it, and one that needs a scalar is not handed a misleading empty string.
        var probe = Probe("""{"meta":{"version":1},"samples":[1,2,3]}""");

        probe.JsonValues!["meta"].Should().BeNull();
        probe.JsonValues["samples"].Should().BeNull();

        // Nested names are collected too, flat. Several classifiers key on a property that is
        // nested in some releases of a format and top-level in others, and the prototype's reader
        // made no distinction either.
        probe.JsonTags.Should().BeEquivalentTo(["meta", "version", "samples"]);
        probe.JsonValues["version"].Should().Be("1");
    }

    [Fact]
    public void Reads_the_leading_properties_of_json_cut_off_by_the_head()
    {
        // The ordinary case for a real export: the head stops mid-document, and the properties
        // every classifier keys on are at the front.
        var probe = Probe("""{"exportVersion":"1.3","date":"2014-10-27","samples":[1,2,3""");

        probe.JsonValues.Should().ContainKey("exportVersion");
        probe.JsonValues.Should().ContainKey("date");
    }

    [Fact]
    public void Property_names_are_matched_without_regard_to_case()
    {
        Probe("""{"Date":"2014-10-27"}""").JsonValues.Should().ContainKey("date");
    }

    [Fact]
    public void A_csv_head_yields_no_json()
    {
        Probe("timestamp,steps\n2014-10-27,8123\n").JsonValues.Should().BeNull();
    }

    [Fact]
    public void Reads_xml_element_and_attribute_names()
    {
        var probe = Probe("""<?xml version="1.0"?><gpx version="1.1"><trk><trkseg/></trk></gpx>""");

        probe.XmlTags.Should().Contain("gpx").And.Contain("trkseg").And.Contain("version");
    }

    [Fact]
    public void Reads_xml_through_a_byte_order_mark()
    {
        // The retry the prototype needed to classify KML at all: the mark is legal in the file and
        // illegal mid-string to XmlReader.
        var probe = Probe("﻿<?xml version=\"1.0\"?><kml><Document/></kml>");

        probe.XmlTags.Should().Contain("kml");
    }

    [Fact]
    public void Keeps_the_tags_it_reached_before_the_head_ran_out()
    {
        var probe = Probe("""<?xml version="1.0"?><gpx version="1.1"><trk><trkseg><trkpt""");

        probe.XmlTags.Should().Contain("gpx");
    }

    [Fact]
    public void Paths_are_ordered_so_a_path_reading_classifier_cannot_depend_on_query_order()
    {
        var probe = new FileProbe("hash", "x"u8.ToArray(), ["b/second.csv", "a/first.csv"]);

        probe
            .Paths.Should()
            .BeEquivalentTo(["a/first.csv", "b/second.csv"], options =>
                options.WithStrictOrdering()
            );
        probe.Path.Should().Be("a/first.csv");
        probe.Extension.Should().Be(".csv");
    }

    [Fact]
    public void A_path_segment_matches_on_any_of_the_paths_the_blob_was_filed_under()
    {
        // Content-addressed storage means one blob can arrive by several paths, so "is this the
        // daily roll-up" has to be asked of all of them.
        var probe = new FileProbe("hash", "x"u8.ToArray(), ["a/heart_rate.csv", "b/daily/hr.csv"]);

        probe.HasPathSegment("daily").Should().BeTrue();
        probe.HasPathSegment("weekly").Should().BeFalse();
    }

    [Fact]
    public void An_entry_with_no_manifest_row_has_an_empty_path_rather_than_throwing()
    {
        var probe = new FileProbe("hash", "x"u8.ToArray(), []);

        probe.Path.Should().BeEmpty();
        probe.Extension.Should().BeEmpty();
    }

    private static FileProbe Probe(string content) =>
        new("hash", new UTF8Encoding(false).GetBytes(content), ["sample.txt"]);
}
