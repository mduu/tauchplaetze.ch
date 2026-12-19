namespace Tauchplaetze.Core.Features.Media;

/// <summary>
/// Speicher der Fotos (`infrastructure.md`, Container). Hochgeladene Dateien liegen privat in `media-pending`.
/// Erst die Freigabe einer Version kopiert die Bildgrössen in den Container `media`. Aus ihm liefert die App sie öffentlich aus. Das Original bleibt privat.
/// </summary>
internal interface IMediaStore
{
    /// <summary>Speichert eine Datei eines Fotos im privaten Container.</summary>
    Task SavePending(Guid mediaId, string name, byte[] content, string contentType, CancellationToken ct);

    /// <summary>Lädt eine Datei aus dem privaten Container. <c>null</c>, wenn es sie nicht gibt.</summary>
    Task<byte[]?> LoadPending(Guid mediaId, string name, CancellationToken ct);

    /// <summary>Kopiert Dateien in den Container `media`. Ein zweiter Aufruf überschreibt sie mit demselben Inhalt.</summary>
    Task Publish(Guid mediaId, IReadOnlyList<string> names, CancellationToken ct);

    /// <summary>Lädt eine öffentliche Datei. <c>null</c>, wenn es sie nicht gibt.</summary>
    Task<byte[]?> LoadPublic(Guid mediaId, string name, CancellationToken ct);

    /// <summary>Speichert eine Datei direkt im Container `media`, z.B. beim Import eines Inhaltspakets.</summary>
    Task SavePublic(Guid mediaId, string name, byte[] content, CancellationToken ct);

    /// <summary>Löscht alle privaten Dateien eines Fotos, auch das Original.</summary>
    Task DeletePending(Guid mediaId, CancellationToken ct);

    /// <summary>Löscht alle öffentlichen Dateien eines Fotos. Ein Cache davor (Cloudflare) behält sie, bis er abläuft oder geleert wird.</summary>
    Task DeletePublic(Guid mediaId, CancellationToken ct);

    /// <summary>Die öffentliche Adresse einer Datei. Ohne <see cref="MediaOptions.PublicBaseUri"/> relativ zur Website.</summary>
    Uri PublicUri(Guid mediaId, string name);
}
