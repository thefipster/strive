using Fip.Strive.Application.Features.Classification.Models;

namespace Fip.Strive.Application.Features.Classification.Services.Contracts;

/// <summary>Runs the whole classifier set over one probe.</summary>
public interface IClassificationEngine
{
    ClassificationReport Classify(FileProbe probe);
}
