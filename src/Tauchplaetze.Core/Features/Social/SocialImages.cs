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

/// <summary>Feed-Post zu einer neuen Funktion (Story 010), mit oder ohne Screenshot der CI.</summary>
internal record FeatureImage(string Label, string Title, string Text, byte[]? Screenshot, string Footer);

/// <summary>Feed-Post zu einem neu beschriebenen Platz (Story 010).</summary>
/// <summary>Post zu einem Eintrag des SUSV (Story 013). <paramref name="Alert"/>: Sperrung oder Warnung, Plakette in der Signalfarbe.</summary>
internal record SusvImage(string Badge, bool Alert, string Label, string Title, string? Period, string? Text, string SitesLabel, string Sites, string Source, string Footer);

internal record NewSiteImage(string Badge, string Label, string Name, string Place, byte[]? Photo, string? PhotoCredit, string? Teaser, IReadOnlyList<string> Chips, string Footer, bool SusvLogo = false);

/// <summary>Zeichnet die Bilder für Instagram in den Farben und Schriften der App (`design-system.md`). JPEG, weil Instagram nur JPEG annimmt.</summary>
internal class SocialImageRenderer(SocialFonts fonts)
{
    public const int Width = 1080;
    public const int StoryHeight = 1920;
    public const int FeedHeight = 1350;

    private const int Margin = 90;
    private const int HeroHeight = 820;
    private const int SiteHeroHeight = 760;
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

    public byte[] Feature(FeatureImage feature)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, FeedHeight));
        var canvas = surface.Canvas;
        canvas.Clear(Background);
        DrawSonar(canvas);

        if (feature.Screenshot is not null && SKBitmap.Decode(feature.Screenshot) is { } screenshot)
        {
            using (screenshot)
            {
                DrawText(canvas, feature.Label.ToUpperInvariant(), Margin, 170, fonts.Mono, 30, Accent);
                var top = DrawWrapped(canvas, feature.Title, Margin, 270, 800, fonts.Display, 96, Text, maxLines: 2) - 40;
                var box = new SKRect(Margin, top, Width - Margin, FeedHeight - 320);
                DrawScreenshot(canvas, screenshot, box);
                DrawWrapped(canvas, feature.Text, Margin, FeedHeight - 250, Width - 2 * Margin, fonts.Sans, 36, TextSoft, maxLines: 2, lineHeight: 1.3f);
            }
        }
        else
        {
            DrawText(canvas, feature.Label.ToUpperInvariant(), Margin, 330, fonts.Mono, 30, Accent);
            var y = DrawWrapped(canvas, feature.Title, Margin, 470, Width - 2 * Margin, fonts.Display, 120, Text, maxLines: 3);
            const float textSize = 44;
            const float lineHeight = 1.32f;
            var textWidth = Width - 2 * Margin - 112;
            var room = (int)((FeedHeight - 200 - (y - 40) - 84) / (textSize * lineHeight));
            var lines = Math.Min(Wrap(feature.Text, fonts.Sans, textSize, textWidth).Count, Math.Max(room, 1));
            var card = new SKRect(Margin, y - 40, Width - Margin, y - 40 + lines * textSize * lineHeight + 84);
            DrawCard(canvas, card, Surface, 36);
            DrawWrapped(canvas, feature.Text, card.Left + 56, card.Top + 88, textWidth, fonts.Sans, textSize, TextSoft, maxLines: lines, lineHeight);
        }

        DrawFeedFooter(canvas, feature.Footer);
        return Encode(surface);
    }

    public byte[] NewSite(NewSiteImage site)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, FeedHeight));
        var canvas = surface.Canvas;
        canvas.Clear(Background);

        DrawPhoto(canvas, site.Photo, SiteHeroHeight, shadeFrom: 360, shadeTo: 255);
        DrawPill(canvas, site.Badge.ToUpperInvariant(), 40, 100, fonts.Mono, 30, Background, Accent, null, alignRight: false);
        if (site.PhotoCredit is not null)
        {
            DrawPill(canvas, site.PhotoCredit, Width - 40, 190, fonts.Mono, 22, Text, Background.WithAlpha(180), null, alignRight: true);
        }

        if (site.SusvLogo)
        {
            DrawSusvLogo(canvas, new SKRect(Width - 340, 40, Width - 40, 130));
        }

        DrawText(canvas, site.Label.ToUpperInvariant(), Margin, 590, fonts.Mono, 30, Accent);
        DrawText(canvas, site.Name, Margin, 695, fonts.Display, Fit(site.Name, fonts.Display, 112, Width - 2 * Margin), Text);
        DrawText(canvas, site.Place, Margin, 752, fonts.Sans, 38, TextSoft);

        var y = 860f;
        if (site.Teaser is not null)
        {
            y = DrawWrapped(canvas, site.Teaser, Margin, y, Width - 2 * Margin, fonts.Sans, 38, TextSoft, maxLines: 3, lineHeight: 1.3f) + 30;
        }

        DrawChips(canvas, site.Chips, y);
        DrawFeedFooter(canvas, site.Footer);
        return Encode(surface);
    }

    private void DrawHero(SKCanvas canvas, StoryImage story)
    {
        DrawPhoto(canvas, story.Photo, HeroHeight, shadeFrom: 380, shadeTo: 235);

        if (story.PhotoCredit is not null)
        {
            DrawPill(canvas, story.PhotoCredit, Width - 40, 200, fonts.Mono, 24, Text, Background.WithAlpha(180), null, alignRight: true);
        }

        DrawText(canvas, story.Label.ToUpperInvariant(), Margin, 600, fonts.Mono, 34, TextSoft);
        DrawText(canvas, story.Name, Margin, 720, fonts.Display, Fit(story.Name, fonts.Display, 120, Width - 2 * Margin), Text);
        DrawText(canvas, story.Place, Margin, 785, fonts.Sans, 40, TextSoft);
    }

    /// <summary>Foto über die ganze Breite (ohne Foto die Fläche), unten mit Verlauf ins Dunkle für die Schrift.</summary>
    private static void DrawPhoto(SKCanvas canvas, byte[]? content, float height, float shadeFrom, byte shadeTo)
    {
        var area = new SKRect(0, 0, Width, height);
        using (var fill = new SKPaint { Color = Epilimnion })
        {
            canvas.DrawRect(area, fill);
        }

        if (content is not null && SKBitmap.Decode(content) is { } photo)
        {
            using (photo)
            using (var image = SKImage.FromBitmap(photo))
            {
                canvas.DrawImage(image, Cover(photo.Width, photo.Height, area), area, new SKSamplingOptions(SKCubicResampler.Mitchell));
            }
        }

        using var shade = new SKPaint();
        shade.Shader = SKShader.CreateLinearGradient(new SKPoint(0, shadeFrom), new SKPoint(0, height), [Background.WithAlpha(0), Background.WithAlpha(shadeTo)], SKShaderTileMode.Clamp);
        canvas.DrawRect(new SKRect(0, shadeFrom, Width, height), shade);
    }

    /// <summary>Bögen wie die Pings eines Sonars oben rechts, das Zeichen fürs Echolot.</summary>
    private static void DrawSonar(SKCanvas canvas)
    {
        using var paint = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, Color = Accent };
        foreach (var (radius, alpha, stroke) in new[] { (120f, 140, 3f), (240f, 82, 2.5f), (360f, 46, 2f), (480f, 23, 1.5f) })
        {
            paint.Color = Accent.WithAlpha((byte)alpha);
            paint.StrokeWidth = stroke;
            canvas.DrawCircle(Width + 40, -40, radius, paint);
        }

        paint.Style = SKPaintStyle.Fill;
        paint.Color = Accent;
        canvas.DrawCircle(Width - 50, 50, 9, paint);
    }

    /// <summary>Der Screenshot füllt die Breite, oben bündig. Was unten nicht Platz hat, fällt weg.</summary>
    private static void DrawScreenshot(SKCanvas canvas, SKBitmap screenshot, SKRect box)
    {
        var scale = box.Width / screenshot.Width;
        var source = SKRect.Create(0, 0, screenshot.Width, Math.Min(screenshot.Height, box.Height / scale));
        var target = new SKRect(box.Left, box.Top, box.Right, box.Top + source.Height * scale);
        canvas.Save();
        using (var clip = new SKRoundRect(target, 36))
        {
            canvas.ClipRoundRect(clip, antialias: true);
        }

        using (var image = SKImage.FromBitmap(screenshot))
        {
            canvas.DrawImage(image, source, target, new SKSamplingOptions(SKCubicResampler.Mitchell));
        }

        canvas.Restore();
        using var border = new SKPaint { IsAntialias = true, Style = SKPaintStyle.Stroke, StrokeWidth = 2, Color = Border };
        canvas.DrawRoundRect(target, 36, 36, border);
    }

    private void DrawChips(SKCanvas canvas, IReadOnlyList<string> chips, float baseline)
    {
        using var font = new SKFont(fonts.Mono, 24);
        var x = (float)Margin;
        foreach (var chip in chips.Select(c => c.ToUpperInvariant()))
        {
            var width = font.MeasureText(chip) + 56;
            if (x + width > Width - Margin)
            {
                x = Margin;
                baseline += 70;
            }

            DrawPill(canvas, chip, x, baseline, fonts.Mono, 24, TextSoft, null, Pill, alignRight: false);
            x += width + 14;
        }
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

    public byte[] Susv(SusvImage entry)
    {
        using var surface = SKSurface.Create(new SKImageInfo(Width, FeedHeight));
        var canvas = surface.Canvas;
        canvas.Clear(Background);

        DrawSusvLogo(canvas, new SKRect(Width - Margin - 400, 80, Width - Margin, 200));
        DrawPill(canvas, entry.Badge.ToUpperInvariant(), Margin, 160, fonts.Mono, 30, Background, entry.Alert ? Signal : Accent, null, alignRight: false);
        DrawText(canvas, entry.Label.ToUpperInvariant(), Margin, 300, fonts.Mono, 30, Accent);
        var y = DrawWrapped(canvas, entry.Title, Margin, 400, Width - 2 * Margin, fonts.Display, 84, Text, maxLines: 3);
        if (entry.Period is not null)
        {
            DrawText(canvas, entry.Period, Margin, y + 6, fonts.Sans, 40, entry.Alert ? Signal : TextSoft);
            y += 60;
        }

        const float sitesAt = FeedHeight - 320;
        if (entry.Text is not null)
        {
            const float textSize = 38;
            const float lineHeight = 1.3f;
            var textWidth = Width - 2 * Margin - 112;
            var room = (int)((sitesAt - 90 - (y + 10) - 84) / (textSize * lineHeight));
            if (room > 0)
            {
                var lines = Math.Min(Wrap(entry.Text, fonts.Sans, textSize, textWidth).Count, room);
                var card = new SKRect(Margin, y + 10, Width - Margin, y + 10 + lines * textSize * lineHeight + 84);
                DrawCard(canvas, card, Surface, 36);
                DrawWrapped(canvas, entry.Text, card.Left + 56, card.Top + 88, textWidth, fonts.Sans, textSize, TextSoft, maxLines: lines, lineHeight);
            }
        }

        DrawText(canvas, entry.SitesLabel.ToUpperInvariant(), Margin, sitesAt, fonts.Mono, 26, Muted);
        DrawWrapped(canvas, entry.Sites, Margin, sitesAt + 56, Width - 2 * Margin, fonts.Sans, 38, Text, maxLines: 2, lineHeight: 1.25f);
        DrawText(canvas, entry.Source, Margin, FeedHeight - 160, fonts.Sans, 24, Muted);
        DrawFeedFooter(canvas, entry.Footer);
        return Encode(surface);
    }

    /// <summary>Das Logo des SUSV mit Namen, unverändert auf einer hellen Fläche (Story 002, «Logo»).</summary>
    private static void DrawSusvLogo(SKCanvas canvas, SKRect box)
    {
        if (SusvLogo.Value is not { } logo)
        {
            return;
        }

        using var paint = new SKPaint { IsAntialias = true, Color = SKColors.White };
        canvas.DrawRoundRect(box, 20, 20, paint);
        var inner = SKRect.Inflate(box, -20, -16);
        var scale = Math.Min(inner.Width / logo.Width, inner.Height / logo.Height);
        var size = new SKSize(logo.Width * scale, logo.Height * scale);
        var target = SKRect.Create(inner.MidX - size.Width / 2, inner.MidY - size.Height / 2, size.Width, size.Height);
        using var image = SKImage.FromBitmap(logo);
        canvas.DrawImage(image, target, new SKSamplingOptions(SKCubicResampler.Mitchell));
    }

    private static readonly Lazy<SKBitmap?> SusvLogo = new(() =>
    {
        using var stream = typeof(SocialImageRenderer).Assembly.GetManifestResourceStream("Social.Susv.logo.jpg");
        return stream is null ? null : SKBitmap.Decode(stream);
    });

    private void DrawFooter(SKCanvas canvas, float y, string pill)
    {
        DrawText(canvas, "tauchplaetze.ch", Margin, y, fonts.Display, 48, Text);
        DrawPill(canvas, pill.ToUpperInvariant(), Width - Margin, y, fonts.Mono, 28, Accent, null, Pill, alignRight: true);
    }

    /// <summary>Fuss der Feed-Posts: etwas kleiner als in der Story, damit Logo und Pille nebeneinander Platz haben.</summary>
    private void DrawFeedFooter(SKCanvas canvas, string pill)
    {
        DrawText(canvas, "tauchplaetze.ch", Margin, FeedHeight - 90, fonts.Display, 44, Text);
        DrawPill(canvas, pill.ToUpperInvariant(), Width - Margin, FeedHeight - 90, fonts.Mono, 24, Accent, null, Pill, alignRight: true);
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
    private static float DrawWrapped(SKCanvas canvas, string text, float x, float baseline, float width, SKTypeface typeface, float size, SKColor color, int maxLines, float lineHeight = 1.05f)
    {
        using var font = new SKFont(typeface, size);
        var lines = Wrap(text, typeface, size, width);
        if (lines.Count > maxLines)
        {
            lines = [.. lines.Take(maxLines - 1), Ellipsis(lines[maxLines - 1], font, width)];
        }

        var y = baseline;
        foreach (var l in lines)
        {
            DrawText(canvas, l, x, y, typeface, size, color);
            y += size * lineHeight;
        }

        return y;
    }

    private static List<string> Wrap(string text, SKTypeface typeface, float size, float width)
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
        return lines;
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
