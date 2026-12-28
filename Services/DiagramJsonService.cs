using System.Text.Json;
using System.Text.Json.Serialization;
using ZukaiPad.Models;

namespace ZukaiPad.Services;

/// <summary>
/// 図解ドキュメントのローカル JSON 保存・読込を担当するサービス。
/// </summary>
public sealed class DiagramJsonService
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters =
        {
            new JsonStringEnumConverter()
        }
    };

    public async Task SaveAsync(
        string filePath,
        DiagramDocument document,
        CancellationToken cancellationToken = default)
    {
        await using FileStream stream = File.Create(filePath);
        await JsonSerializer.SerializeAsync(stream, document, SerializerOptions, cancellationToken);
    }

    public async Task<DiagramDocument> LoadAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        await using FileStream stream = File.OpenRead(filePath);
        DiagramDocument? document = await JsonSerializer.DeserializeAsync<DiagramDocument>(
            stream,
            SerializerOptions,
            cancellationToken);

        if (document is null)
        {
            throw new InvalidDataException("Invalid diagram JSON file.");
        }

        return document;
    }
}
