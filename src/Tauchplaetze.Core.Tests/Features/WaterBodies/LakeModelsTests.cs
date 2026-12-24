using System.Buffers.Binary;
using Tauchplaetze.Core.Features.WaterBodies;

namespace Tauchplaetze.Core.Tests.Features.WaterBodies;

public class LakeModelsTests
{
    public static TheoryData<string> Slugs => [.. LakeModels.All.Keys];

    [Theory]
    [MemberData(nameof(Slugs))]
    public void Die_Datei_passt_zu_den_Massen_und_jeder_Fluss_liegt_am_Ufer(string slug)
    {
        // Arrange
        var model = LakeModels.For(slug)!;

        // Act
        var file = File.ReadAllBytes(Path.Combine(ModelDirectory(), $"{slug}.bin"));

        // Assert
        Assert.Equal(model.Columns * model.Rows * 3, file.Length);
        Assert.All(model.Rivers, river => Assert.True(MetresToShore(model, file, river) <= model.Cell * 2, $"{river.Name.De}: {MetresToShore(model, file, river):0} m"));
    }

    [Fact]
    public void Jede_Datei_hat_ihre_Masse()
    {
        // Act
        var files = Directory.GetFiles(ModelDirectory(), "*.bin").Select(Path.GetFileNameWithoutExtension);

        // Assert
        Assert.Equal(LakeModels.All.Keys.Order(), files.Order());
    }

    private static double MetresToShore(LakeModel model, byte[] file, LakeRiver river)
    {
        var (east, north) = ToLv95(river.Latitude, river.Longitude);
        return Enumerable.Range(0, model.Columns * model.Rows)
            .Where(i => BinaryPrimitives.ReadInt16LittleEndian(file.AsSpan(i * 2)) == 0)
            .Min(i => Math.Sqrt(Math.Pow(model.East + i % model.Columns * model.Cell - east, 2) + Math.Pow(model.North + i / model.Columns * model.Cell - north, 2)));
    }

    private static (double East, double North) ToLv95(double latitude, double longitude)
    {
        var phi = (latitude * 3600 - 169028.66) / 10000;
        var lambda = (longitude * 3600 - 26782.5) / 10000;
        return (
            2600072.37 + 211455.93 * lambda - 10938.51 * lambda * phi - 0.36 * lambda * phi * phi - 44.54 * Math.Pow(lambda, 3),
            1200147.07 + 308807.95 * phi + 3745.25 * lambda * lambda + 76.63 * phi * phi - 194.56 * lambda * lambda * phi + 119.79 * Math.Pow(phi, 3));
    }

    private static string ModelDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "Tauchplaetze.slnx")))
        {
            directory = directory.Parent;
        }

        return Path.Combine(directory?.FullName ?? throw new DirectoryNotFoundException("Tauchplaetze.slnx"), "Tauchplaetze.Web", "wwwroot", "lakes3d");
    }
}
