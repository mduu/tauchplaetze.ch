using Tauchplaetze.Core.CrossCutting.Hosting;
using Tauchplaetze.Core.Features.Analytics;

namespace Tauchplaetze.Core.Tests.Features.Analytics;

/// <remarks>Story 011, «Was gezählt wird».</remarks>
public class ClassifierTests
{
    private const string Chrome = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

    [Theory]
    [InlineData("/de", PageKind.Start, "", "de")]
    [InlineData("/fr/", PageKind.Start, "", "fr")]
    [InlineData("/de/tauchplaetze", PageKind.Directory, "", "de")]
    [InlineData("/it/siti-di-immersione/Riff-Williams", PageKind.DiveSite, "riff-williams", "it")]
    [InlineData("/en/dive-sites/new", PageKind.Other, "", "en")]
    [InlineData("/de/tauchplaetze/riff-williams/versionen", PageKind.Other, "", "de")]
    [InlineData("/fr/eaux", PageKind.WaterBodies, "", "fr")]
    [InlineData("/en/waters/zuerichsee", PageKind.WaterBody, "zuerichsee", "en")]
    [InlineData("/it/ecoscandaglio", PageKind.Echolot, "", "it")]
    [InlineData("/en/about", PageKind.About, "", "en")]
    [InlineData("/fr/partenaires", PageKind.Partner, "", "fr")]
    [InlineData("/de/schifffahrt", PageKind.Shipping, "", "de")]
    [InlineData("/de/prognose", PageKind.Forecast, "", "de")]
    [InlineData("/it/stazioni-di-ricarica", PageKind.FillingStations, "", "it")]
    [InlineData("/fr/stations-de-gonflage/7oceans-gmbh", PageKind.FillingStation, "7oceans-gmbh", "fr")]
    [InlineData("/en/tauchplaetze", PageKind.Other, "", "en")]
    public void Der_Pfad_bestimmt_Art_Key_und_Sprache_der_Seite_in_allen_Sprachen(string path, PageKind kind, string key, string language)
    {
        // Act
        var hit = PageClassifier.Classify(path);

        // Assert
        Assert.Equal(new PageHit(kind, key, language), hit);
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/admin/plattform")]
    [InlineData("/de/account/sign-in")]
    [InlineData("/_framework/blazor.web.js")]
    [InlineData("/api/platform/content-export")]
    [InlineData("/3d/abc.bin")]
    [InlineData("/health")]
    [InlineData("/robots.txt")]
    [InlineData("/xx/tauchplaetze")]
    public void Admin_Konto_Endpunkte_und_Pfade_ohne_Sprache_sind_keine_Seite(string path)
    {
        // Act
        var hit = PageClassifier.Classify(path);

        // Assert
        Assert.Null(hit);
    }

    [Theory]
    [InlineData("/wp-login.php", true)]
    [InlineData("/blog/wp-includes/wlwmanifest", true)]
    [InlineData("/wordpress", true)]
    [InlineData("/admin.php", true)]
    [InlineData("/index.ASPX", true)]
    [InlineData("/.env", true)]
    [InlineData("/.git/config", true)]
    [InlineData("/.well-known/traffic-advice", true)]
    [InlineData("/cgi-bin/luci", true)]
    [InlineData("/phpmyadmin/", true)]
    [InlineData("/vendor/phpunit/phpunit/src/Util/PHP/eval-stdin", true)]
    [InlineData("/backup.sql", true)]
    [InlineData("/site.zip", true)]
    [InlineData("/sitemap_index.xml", true)]
    [InlineData("/de/tauchplaetze/alter-link", false)]
    [InlineData("/de/tauchplaetze/riff.williams", false)]
    [InlineData("/fr/eaux/lac-leman", false)]
    [InlineData("/de/wpa-gelaende", false)]
    public void Typische_Adressen_von_Scannern_gelten_als_Probe(string path, bool probe)
    {
        // Act
        var isProbe = PageClassifier.IsProbe(path);

        // Assert
        Assert.Equal(probe, isProbe);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (compatible; Googlebot/2.1; +http://www.google.com/bot.html)", "Googlebot")]
    [InlineData("Mozilla/5.0 (compatible; bingbot/2.0; +http://www.bing.com/bingbot.htm)", "Bingbot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; GPTBot/1.2; +https://openai.com/gptbot)", "GPTBot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko); compatible; ChatGPT-User/1.0; +https://openai.com/bot", "ChatGPT-User")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; ClaudeBot/1.0; +claudebot@anthropic.com)", "ClaudeBot")]
    [InlineData("Mozilla/5.0 AppleWebKit/537.36 (KHTML, like Gecko; compatible; Claude-User/1.0)", "Claude-User")]
    [InlineData("facebookexternalhit/1.1 (+http://www.facebook.com/externalhit_uatext.php)", "facebookexternalhit")]
    [InlineData("Mozilla/5.0+(compatible; UptimeRobot/2.0; http://www.uptimerobot.com/)", "UptimeRobot")]
    [InlineData("Mozilla/5.0 (compatible; SomeNewCrawler/0.1)", BotDetector.Other)]
    [InlineData("python-requests/2.32.3", BotDetector.Other)]
    [InlineData("curl/8.7.1", BotDetector.Other)]
    [InlineData("Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) HeadlessChrome/120.0.0.0 Safari/537.36", BotDetector.Other)]
    [InlineData("", BotDetector.Other)]
    [InlineData(null, BotDetector.Other)]
    [InlineData(Chrome, null)]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1", null)]
    public void Bots_erkennt_der_User_Agent_unbekannte_und_leere_heissen_andere(string? userAgent, string? bot)
    {
        // Act
        var detected = BotDetector.Detect(userAgent);

        // Assert
        Assert.Equal(bot, detected);
    }

    [Theory]
    [InlineData("Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1", DeviceClass.Mobile)]
    [InlineData("Mozilla/5.0 (Linux; Android 14; Pixel 8) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36", DeviceClass.Mobile)]
    [InlineData("Mozilla/5.0 (Linux; Android 14; SM-X710) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36", DeviceClass.Tablet)]
    [InlineData("Mozilla/5.0 (iPad; CPU OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1", DeviceClass.Tablet)]
    [InlineData(Chrome, DeviceClass.Desktop)]
    [InlineData("Mozilla/5.0 (Macintosh; Intel Mac OS X 14_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Safari/605.1.15", DeviceClass.Desktop)]
    public void Das_Geraet_folgt_aus_dem_User_Agent(string userAgent, DeviceClass device)
    {
        // Act
        var detected = DeviceDetector.Detect(userAgent);

        // Assert
        Assert.Equal(device, detected);
    }

    [Theory]
    [InlineData("https://www.google.ch/", null, "google")]
    [InlineData("https://www.google.co.uk/", null, "google")]
    [InlineData("android-app://com.google.android.googlequicksearchbox/", null, "google")]
    [InlineData("https://www.bing.com/search?q=tauchen", null, "bing")]
    [InlineData("https://duckduckgo.com/", null, "duckduckgo")]
    [InlineData("https://www.ecosia.org/", null, "ecosia")]
    [InlineData("https://search.yahoo.com/", null, "yahoo")]
    [InlineData("https://www.startpage.com/", null, SourceClassifier.OtherSearch)]
    [InlineData("https://l.instagram.com/?u=x", null, "instagram")]
    [InlineData("https://l.facebook.com/", null, "facebook")]
    [InlineData("https://m.facebook.com/", null, "facebook")]
    [InlineData("https://forum.tauchclub-beispiel.ch/thread/42", null, "tauchclub-beispiel.ch")]
    [InlineData("https://news.example.co.uk/a", null, "example.co.uk")]
    [InlineData("https://www.tauchplaetze.ch/de", null, SourceClassifier.Direct)]
    [InlineData(null, null, SourceClassifier.Direct)]
    [InlineData("kein link", null, SourceClassifier.Direct)]
    [InlineData("https://www.google.ch/", "Instagram", "instagram")]
    [InlineData(null, "ig", "instagram")]
    [InlineData(null, "Newsletter 12/2026", "newsletter122026")]
    public void Die_Herkunft_kommt_aus_utm_source_sonst_aus_dem_Referer(string? referer, string? utmSource, string source)
    {
        // Act
        var classified = SourceClassifier.Classify(referer, utmSource, "tauchplaetze.ch");

        // Assert
        Assert.Equal(source, classified);
    }
}
