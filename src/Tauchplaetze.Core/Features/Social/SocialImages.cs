using SkiaSharp;

namespace Tauchplaetze.Core.Features.Social;

/// <summary>Inhalt der Story «Bester Platz heute», fertig formatiert.</summary>
internal record StoryImage(
    string Label,
    string Name,
    string Place,
    decimal Index,
    byte[]? Photo,
    string? PhotoCredit,
    IReadOnlyList<ImageValue> Values,
    ImageThermocline? Thermocline,
    string Reasons,
    string Sources,
    string Footer);

/// <summary>Ein Wert neben dem Index. <paramref name="Signal"/>: in der Farbe der Sprungschicht.</summary>
internal record ImageValue(string Label, string Value, bool Signal = false);

/// <summary>Querschnitt: mit oder ohne Band der Sprungschicht, dazu die Beschriftung.</summary>
internal record ImageThermocline(bool HasBand, string Text, string? Below);

/// <summary>Inhalt des Feed-Posts «Ausblick aufs Wochenende».</summary>
internal record WeekendImage(string Label, string Title, IReadOnlyList<WeekendRow> Rows, string Disclaimer, string Sources);

internal record WeekendRow(decimal Index, string Name, string Water, string Details, string Day);

/// <summary>Zeichnet die Bilder für Instagram in den Farben und Schriften der App (`design-system.md`). JPEG, weil Instagram nur JPEG annimmt.</summary>
internal class SocialImageRenderer(SocialFonts fonts)
{
    public const int Width = 1080;
    public const int StoryHeight = 1920;
    public const int FeedHeight = 1350;

    private const int Margin = 90;
    private const int HeroHeight = 820;
    private const int JpegQuality = 90;

    private static readonly SKColor Background = SKColor.Parse("#071417");
    private static readonly SKColor Surface = SKColor.Parse("#0D2427");
    private static readonly SKColor SurfaceLow = SKColor.Parse("#0A1D20");
    private static readonly SKColor Border = SKColor.Parse("#1D3E41");
    private static readonly SKColor Text = SKColor.Parse("#E4EFEC");
    private static readonly SKColor TextSoft = SKColor.Parse("#CFE0DC");
    private static readonly SKColor Muted = SKColor.Parse("#8FAAA6");
    private static readonly SKColor Accent = SKColor.Parse("#7FE3D6");
    private static readonly SKColor Signal = SKColor.Parse("#FF9A4D");
    private static readonly SKColor Pill = SKColor.Parse("#2E5552");
    private static readonly SKColor Epilimnion = SKColor.Parse("#1A5053");
    private static readonly SKColor Metalimnion = SKColor.Parse("#13393C");
    private static readonly SKColor Hypolimnion = SKColor.Parse("#0B272A");
    private static readonly SKColor Rock = SKColor.Parse("#05161A");
    private static readonly SKColor Bubbles = SKColor.Parse("#9FE9DF");

    /// <summary>Die Farben <c>--color-index-*</c> aus `design-system.md`.</summary>
    public static SKColor IndexColor(decimal index) => index switch
    {
        >= 8 => Accent,
        >= 7 => SKColor.Parse("#4FB3A9"),
        _ => SKColor.Parse("#5E9C96"),
    };

    public byte[] Story(StoryImage story)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, StoryHeight));
        var canvas = surface.Canvas;
        canvas.Clear(Background);

        DrawHero(canvas, story);
        DrawIndexCard(canvas, story, top: 870);
        var reasonsAt = 1290f;
        if (story.Thermocline is { } thermocline)
        {
            DrawCrossSection(canvas, thermocline, new SKRect(Margin, 1235, Width - Margin, 1495));
            reasonsAt = 1565;
        }

        DrawWrapped(canvas, story.Reasons, Margin, reasonsAt, Width - 2 * Margin, fonts.Sans, 38, TextSoft, maxLines: 1);
        DrawFooter(canvas, 1665, story.Footer);
        DrawText(canvas, story.Sources, Margin, 1730, fonts.Sans, 24, Muted);
        return Encode(surface);
    }

    public byte[] Weekend(WeekendImage weekend)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, FeedHeight));
        var canvas = surface.Canvas;
        canvas.Clear(Background);

        DrawText(canvas, weekend.Label.ToUpperInvariant(), Margin, 140, fonts.Mono, 30, Muted);
        var y = DrawWrapped(canvas, weekend.Title, Margin, 240, Width - 2 * Margin, fonts.Display, 96, Text, maxLines: 2);
        y += 40;
        foreach (var row in weekend.Rows)
        {
            DrawWeekendRow(canvas, row, y);
            y += 230;
        }

        DrawText(canvas, "tauchplaetze.ch", Margin, FeedHeight - 110, fonts.Display, 44, Text);
        DrawText(canvas, weekend.Disclaimer, Width - Margin, FeedHeight - 110, fonts.Sans, 28, Muted, SKTextAlign.Right);
        DrawText(canvas, weekend.Sources, Margin, FeedHeight - 60, fonts.Sans, 24, Muted);
        return Encode(surface);
    }

    private void DrawHero(SKCanvas canvas, StoryImage story)
    {
        var hero = new SKRect(0, 0, Width, HeroHeight);
        using (var fill = new SKPaint { Color = Epilimnion })
        {
            canvas.DrawRect(hero, fill);
        }

        if (story.Photo is not null && SKBitmap.Decode(story.Photo) is { } photo)
        {
            using (photo)
            using (var image = SKImage.FromBitmap(photo))
            {
                canvas.DrawImage(image, Cover(photo.Width, photo.Height, hero), hero, new SKSamplingOptions(SKCubicResampler.Mitchell));
            }
        }

        using (var shade = new SKPaint())
        {
            shade.Shader = SKShader.CreateLinearGradient(new SKPoint(0, 380), new SKPoint(0, HeroHeight), [Background.WithAlpha(0), Background.WithAlpha(235)], SKShaderTileMode.Clamp);
            canvas.DrawRect(new SKRect(0, 380, Width, HeroHeight), shade);
        }

        if (story.PhotoCredit is not null)
        {
            DrawPill(canvas, story.PhotoCredit, Width - 40, 200, fonts.Mono, 24, Text, Background.WithAlpha(180), null, alignRight: true);
        }

        DrawText(canvas, story.Label.ToUpperInvariant(), Margin, 600, fonts.Mono, 34, TextSoft);
        DrawText(canvas, story.Name, Margin, 720, fonts.Display, Fit(story.Name, fonts.Display, 120, Width - 2 * Margin), Text);
        DrawText(canvas, story.Place, Margin, 785, fonts.Sans, 40, TextSoft);
    }

    private void DrawIndexCard(SKCanvas canvas, StoryImage story, float top)
    {
        var card = new SKRect(Margin, top, Width - Margin, top + 320);
        DrawCard(canvas, card, Surface, 36);
        DrawText(canvas, story.Index.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), card.Left + 56, card.MidY + 75, fonts.Display, 210, IndexColor(story.Index));

        var labelX = card.Left + 470;
        var valueX = labelX + 270;
        var y = card.Top + 95;
        foreach (var value in story.Values)
        {
            DrawText(canvas, value.Label.ToUpperInvariant(), labelX, y, fonts.Mono, 24, Muted);
            DrawText(canvas, value.Value, valueX, y + 4, fonts.SansBold, Fit(value.Value, fonts.SansBold, 42, card.Right - 40 - valueX), value.Signal ? Signal : Text);
            y += 80;
        }
    }

    /// <summary>Wie <c>LakeCrossSection</c> der Seite: drei Schichten, Wellenlinie, Felswand mit Blasen, Sprungschicht als oranges Band.</summary>
    private void DrawCrossSection(SKCanvas canvas, ImageThermocline thermocline, SKRect area)
    {
        canvas.Save();
        using (var clip = new SKRoundRect(area, 28))
        {
            canvas.ClipRoundRect(clip, antialias: true);
        }

        var scale = area.Height / 140f;
        float Y(float depth) => area.Top + depth * scale;
        using var paint = new SKPaint { IsAntialias = true };

        void Band(SKColor color, float from, float to)
        {
            paint.Color = color;
            canvas.DrawRect(new SKRect(area.Left, Y(from), area.Right, Y(to)), paint);
        }

        Band(Surface, 0, 14);
        Band(Epilimnion, 14, 48);
        Band(Metalimnion, 48, 58);
        Band(Hypolimnion, 58, 140);

        var rockStart = area.Right - area.Width * 0.22f;
        var hasBand = thermocline.HasBand;
        if (hasBand)
        {
            paint.Color = Signal.WithAlpha(36);
            canvas.DrawRect(new SKRect(area.Left, Y(48), rockStart, Y(58)), paint);
            paint.Color = Signal;
            paint.StrokeWidth = 2.4f;
            canvas.DrawLine(area.Left, Y(48), rockStart, Y(48), paint);
            canvas.DrawLine(area.Left, Y(58), rockStart, Y(58), paint);
        }

        using (var wave = new SKPathBuilder())
        {
            wave.MoveTo(area.Left, Y(14));
            for (var x = area.Left; x < area.Right; x += 37.5f)
            {
                wave.QuadTo(x + 18.75f, Y(11.5f), x + 37.5f, Y(14));
            }

            paint.Style = SKPaintStyle.Stroke;
            paint.Color = Accent;
            paint.StrokeWidth = 3.5f;
            using var path = wave.Detach();
            canvas.DrawPath(path, paint);
        }

        paint.StrokeWidth = 2.5f;
        paint.Color = Bubbles;
        foreach (var (dx, depth, r) in new[] { (-20f, 100f, 6f), (-11f, 86f, 4.8f), (-21.5f, 72f, 3.9f), (-12.5f, 40f, 3f) })
        {
            canvas.DrawCircle(rockStart + dx, Y(depth), r, paint);
        }

        paint.Style = SKPaintStyle.Fill;
        paint.Color = Rock;
        using (var rock = new SKPathBuilder())
        {
            var w = area.Width / 300f;
            rock.MoveTo(area.Right, Y(14));
            rock.LineTo(area.Right, area.Bottom);
            foreach (var (x, depth) in new[] { (234f, 140f), (243f, 118f), (237f, 98f), (247f, 78f), (240f, 57f), (250f, 36f), (261f, 14f) })
            {
                rock.LineTo(area.Left + x * w, Y(depth));
            }

            rock.Close();
            using var path = rock.Detach();
            canvas.DrawPath(path, paint);
        }

        DrawText(canvas, thermocline.Text, area.Left + 24, hasBand ? Y(55.5f) : Y(36), fonts.Mono, 22, hasBand ? Signal : Bubbles);
        if (thermocline.Below is not null)
        {
            DrawText(canvas, thermocline.Below, area.Left + 24, Y(76), fonts.Mono, 22, Bubbles);
        }

        canvas.Restore();
    }

    private void DrawWeekendRow(SKCanvas canvas, WeekendRow row, float top)
    {
        var card = new SKRect(Margin, top, Width - Margin, top + 200);
        DrawCard(canvas, card, SurfaceLow, 28);
        DrawText(canvas, row.Index.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture), card.Left + 40, card.MidY + 34, fonts.Display, 96, IndexColor(row.Index));
        var x = card.Left + 230;
        var width = card.Right - 170 - x;
        DrawText(canvas, row.Name, x, card.Top + 66, fonts.Display, Fit(row.Name, fonts.Display, 46, width), Text);
        DrawText(canvas, row.Water, x, card.Top + 114, fonts.Sans, 30, Muted);
        DrawText(canvas, row.Details, x, card.Top + 160, fonts.Sans, Fit(row.Details, fonts.Sans, 30, width), Signal);
        DrawText(canvas, row.Day.ToUpperInvariant(), card.Right - 40, card.MidY + 10, fonts.Mono, 30, Muted, SKTextAlign.Right);
    }

    private void DrawFooter(SKCanvas canvas, float y, string pill)
    {
        DrawText(canvas, "tauchplaetze.ch", Margin, y, fonts.Display, 48, Text);
        DrawPill(canvas, pill.ToUpperInvariant(), Width - Margin, y, fonts.Mono, 28, Accent, null, Pill, alignRight: true);
    }

    private static void DrawCard(SKCanvas canvas, SKRect rect, SKColor fill, float radius)
    {
        using var paint = new SKPaint { IsAntialias = true, Color = fill };
        canvas.DrawRoundRect(rect, radius, radius, paint);
        paint.Style = SKPaintStyle.Stroke;
        paint.StrokeWidth = 2;
        paint.Color = Border;
        canvas.DrawRoundRect(rect, radius, radius, paint);
    }

    private static void DrawPill(SKCanvas canvas, string text, float x, float baseline, SKTypeface typeface, float size, SKColor color, SKColor? fill, SKColor? stroke, bool alignRight)
    {
        using var font = new SKFont(typeface, size);
        var width = font.MeasureText(text);
        var left = alignRight ? x - width - 56 : x;
        var rect = new SKRect(left, baseline - size - 16, left + width + 56, baseline + 22);
        using var paint = new SKPaint { IsAntialias = true };
        if (fill is { } f)
        {
            paint.Color = f;
            canvas.DrawRoundRect(rect, rect.Height / 2, rect.Height / 2, paint);
        }

        if (stroke is { } s)
        {
            paint.Style = SKPaintStyle.Stroke;
            paint.StrokeWidth = 2;
            paint.Color = s;
            canvas.DrawRoundRect(rect, rect.Height / 2, rect.Height / 2, paint);
        }

        DrawText(canvas, text, left + 28, baseline, typeface, size, color);
    }

    private static void DrawText(SKCanvas canvas, string text, float x, float baseline, SKTypeface typeface, float size, SKColor color, SKTextAlign align = SKTextAlign.Left)
    {
        using var font = new SKFont(typeface, size) { Subpixel = true };
        using var paint = new SKPaint { IsAntialias = true, Color = color };
        canvas.DrawText(text, x, baseline, align, font, paint);
    }

    /// <summary>Bricht Text an Wörtern um und gibt die Grundlinie unter der letzten Zeile zurück.</summary>
    private static float DrawWrapped(SKCanvas canvas, string text, float x, float baseline, float width, SKTypeface typeface, float size, SKColor color, int maxLines)
    {
        using var font = new SKFont(typeface, size);
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length > 0 && font.MeasureText(candidate) > width)
            {
                lines.Add(line);
                line = word;
            }
            else
            {
                line = candidate;
            }
        }

        lines.Add(line);
        if (lines.Count > maxLines)
        {
            lines = [.. lines.Take(maxLines - 1), Ellipsis(lines[maxLines - 1], font, width)];
        }

        var y = baseline;
        foreach (var l in lines)
        {
            DrawText(canvas, l, x, y, typeface, size, color);
            y += size * 1.05f;
        }

        return y;
    }

    /// <summary>Kürzt die letzte sichtbare Zeile so, dass «…» noch Platz hat.</summary>
    private static string Ellipsis(string line, SKFont font, float width)
    {
        var text = line;
        while (text.Length > 0 && font.MeasureText(text + " …") > width)
        {
            var space = text.LastIndexOf(' ');
            text = space > 0 ? text[..space] : "";
        }

        return text.Length == 0 ? "…" : text + " …";
    }

    /// <summary>Verkleinert die Schrift, bis der Text in die Breite passt.</summary>
    private static float Fit(string text, SKTypeface typeface, float size, float width)
    {
        using var font = new SKFont(typeface, size);
        var measured = font.MeasureText(text);
        return measured <= width ? size : Math.Max(size * width / measured, size * 0.5f);
    }

    /// <summary>Ausschnitt des Fotos, der die Fläche füllt (wie <c>object-fit: cover</c>).</summary>
    private static SKRect Cover(int width, int height, SKRect target)
    {
        var scale = Math.Max(target.Width / width, target.Height / height);
        var w = target.Width / scale;
        var h = target.Height / scale;
        return SKRect.Create((width - w) / 2, (height - h) / 2, w, h);
    }

    private static byte[] Encode(SKSurface surface)
    {
        using var image = surface.Snapshot();
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return data.ToArray();
    }
}
