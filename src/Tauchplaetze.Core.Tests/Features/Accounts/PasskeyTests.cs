using Tauchplaetze.Core.Features.Accounts;
using Tauchplaetze.Core.Features.Accounts.Commands;
using Tauchplaetze.Core.Features.Accounts.Queries;
using Tauchplaetze.Core.Tests.Sql;

namespace Tauchplaetze.Core.Tests.Features.Accounts;

public class PasskeyTests(SqlServer sql) : SqlTest(sql)
{
    private const string Host = "tauchplaetze.test";

    private const string PasskeysPath = "/de/account/passkeys";

    private const string Email = "anna@example.org";

    private const string Password = "Felswand-auf-25m";

    private readonly SoftwareAuthenticator device = new($"https://{Host}");

    [SqlFact]
    public async Task Mitwirkende_melden_sich_mit_Passkey_oder_weiter_mit_Passwort_an()
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");

        // Act
        var added = await Add(anna, device, "MacBook", withPasskey: false);
        var withPasskey = await SignIn(device);
        var again = await SignIn(device);
        var withPassword = await SignInWithPassword();
        var passkeys = await Query<GetPasskeysQuery, AccountPasskeys>(new GetPasskeysQuery(anna));
        var personal = await Query<GetPersonalDataQuery, PersonalData?>(new GetPersonalDataQuery(anna));

        // Assert
        Assert.Empty(added.Errors);
        Assert.Equal((SignInStatus.Succeeded, anna, true), (withPasskey.Status, withPasskey.Account?.UserId, withPasskey.Account?.WithPasskey));
        Assert.Equal(SignInStatus.Succeeded, again.Status);
        Assert.Equal((SignInStatus.Succeeded, false), (withPassword.Status, withPassword.PasskeyMissing));
        Assert.Equal(["MacBook"], passkeys.Items.Select(p => p.Name));
        Assert.Equal(["MacBook"], personal!.PasskeyList.Select(p => p.Name));
    }

    [SqlTheory]
    [InlineData(Roles.Moderator)]
    [InlineData(Roles.Admin)]
    public async Task Sobald_Moderation_oder_Admin_einen_Passkey_hat_genuegt_das_Passwort_nicht_mehr_auch_nicht_fuer_alte_Cookies(string role)
    {
        // Arrange
        var anna = await WithRole(role);

        // Act
        var before = await SignInWithPassword();
        await Add(anna, device, "MacBook", withPasskey: false);
        var after = await SignInWithPassword();
        var oldCookie = await Query<GetSignedInAccountQuery, SignedInAccount?>(new GetSignedInAccountQuery(anna, WithPasskey: false));
        var passkeyCookie = await Query<GetSignedInAccountQuery, SignedInAccount?>(new GetSignedInAccountQuery(anna, WithPasskey: true));

        // Assert
        Assert.Equal((SignInStatus.Succeeded, true), (before.Status, before.PasskeyMissing));
        Assert.Equal((SignInStatus.PasskeyRequired, null), (after.Status, after.Account));
        Assert.Null(oldCookie);
        Assert.True(passkeyCookie?.WithPasskey);
    }

    [SqlFact]
    public async Task Eine_alte_Sitzung_mit_Passwort_aendert_keine_Passkeys_mehr_sobald_die_Moderation_einen_hat()
    {
        // Arrange
        var anna = await WithRole(Roles.Moderator);
        await Add(anna, device, "MacBook", withPasskey: false);
        await Add(anna, new SoftwareAuthenticator($"https://{Host}"), "iPhone");

        // Act
        var added = await Add(anna, new SoftwareAuthenticator($"https://{Host}"), "Fremd", withPasskey: false);
        var removed = await Remove(anna, (await IdsOf(anna))[0], withPasskey: false);

        // Assert
        Assert.Equal([AccountError.NotAllowed], added.Errors);
        Assert.Equal([AccountError.NotAllowed], removed.Errors);
        Assert.Equal(2, (await IdsOf(anna)).Count);
    }

    [SqlFact]
    public async Task Moderation_behaelt_den_letzten_Passkey_Mitwirkende_entfernen_auch_den_letzten()
    {
        // Arrange
        var anna = await WithRole(Roles.Moderator);
        var bert = await RegisterConfirmed("bert@example.org", "Bert");
        await Add(anna, device, "MacBook");
        await Add(anna, new SoftwareAuthenticator($"https://{Host}"), "iPhone");
        await Add(bert, new SoftwareAuthenticator($"https://{Host}"), "Laptop");

        // Act
        var foreign = await Remove(bert, (await IdsOf(anna))[0]);
        var first = await Remove(anna, (await IdsOf(anna))[0]);
        var last = await Remove(anna, (await IdsOf(anna))[0]);
        var ofContributor = await Remove(bert, (await IdsOf(bert))[0]);

        // Assert
        Assert.True(foreign.Succeeded);
        Assert.True(first.Succeeded);
        Assert.Equal([AccountError.LastPasskey], last.Errors);
        Assert.True(ofContributor.Succeeded);
        Assert.Equal((1, 0), ((await IdsOf(anna)).Count, (await IdsOf(bert)).Count));
    }

    [SqlTheory]
    [InlineData("https://tauchplaetze.example")]
    [InlineData("http://tauchplaetze.test")]
    [InlineData("https://tauchplaetze.test:8443")]
    public async Task Eine_Antwort_von_einer_fremden_Adresse_legt_keinen_Passkey_an(string origin)
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");

        // Act
        var result = await Add(anna, new SoftwareAuthenticator(origin), "Falle");

        // Assert
        Assert.Equal([AccountError.PasskeyFailed], result.Errors);
        Assert.Empty(await IdsOf(anna));
    }

    [SqlFact]
    public async Task Die_Anmeldung_gilt_nur_von_der_eigenen_Adresse_und_mit_Fingerabdruck_Gesicht_oder_PIN()
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");
        await Add(anna, device, "MacBook");

        // Act
        device.Origin = "https://tauchplaetze.example";
        var foreignSite = await SignIn(device);
        device.Origin = $"https://{Host}";
        device.UserVerified = false;
        var unverified = await SignIn(device);
        device.UserVerified = true;
        var valid = await SignIn(device);

        // Assert
        Assert.Equal(SignInStatus.PasskeyFailed, foreignSite.Status);
        Assert.Equal(SignInStatus.PasskeyFailed, unverified.Status);
        Assert.Equal(SignInStatus.Succeeded, valid.Status);
    }

    [SqlFact]
    public async Task Ein_Konto_hat_hoechstens_zehn_Passkeys()
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");
        for (var i = 1; i <= 9; i++)
        {
            await Add(anna, new SoftwareAuthenticator($"https://{Host}"), $"Gerät {i}");
        }

        // Act
        var tenth = await Add(anna, new SoftwareAuthenticator($"https://{Host}"), "Gerät 10");
        var eleventh = await Add(anna, new SoftwareAuthenticator($"https://{Host}"), "Gerät 11");

        // Assert
        Assert.True(tenth.Succeeded);
        Assert.Equal([AccountError.TooManyPasskeys], eleventh.Errors);
    }

    [SqlTheory]
    [InlineData(0, false)]
    [InlineData(60, true)]
    [InlineData(61, false)]
    public async Task Der_Name_eines_Passkeys_hat_1_bis_60_Zeichen(int length, bool accepted)
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");

        // Act
        var result = await Add(anna, device, $" {new string('x', length)} ");

        // Assert
        Assert.Equal(accepted ? [] : [AccountError.InvalidPasskeyName], result.Errors);
    }

    [SqlFact]
    public async Task Ein_neuer_Passkey_loest_eine_Mail_an_das_Konto_aus_ein_abgelehnter_nicht()
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");
        Sql.Mail.Sent.Clear();

        // Act
        await Add(anna, new SoftwareAuthenticator("https://tauchplaetze.example"), "Falle");
        await Add(anna, device, "MacBook");
        await Sql.DeliverMail();

        // Assert
        var mail = Assert.Single(Sql.Mail.Sent);
        Assert.Equal((Email, "Neuer Passkey für dein Konto auf tauchplaetze.ch"), (mail.To, mail.Subject));
        Assert.Equal("https://tauchplaetze.test/de/account/passkeys", Sql.Mail.LinkTo(Email));
    }

    [SqlFact]
    public async Task Eine_Aufgabe_gilt_fuenf_Minuten_und_nur_fuer_das_eigene_Konto()
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");
        var bert = await RegisterConfirmed("bert@example.org", "Bert");
        await Add(anna, device, "MacBook");
        var signIn = await SignInChallenge();
        var creation = await CreationChallenge(anna);
        var other = new SoftwareAuthenticator($"https://{Host}");

        // Act
        var forBert = await Command<AddPasskeyCommand, AccountResult>(new AddPasskeyCommand(bert, true, Host, other.Create(creation.OptionsJson), creation.State, "Fremd", PasskeysPath));
        Sql.Time.Now += TimeSpan.FromMinutes(5) + TimeSpan.FromSeconds(1);
        var expired = await Command<SignInWithPasskeyCommand, SignInOutcome>(new SignInWithPasskeyCommand(Host, device.Get(signIn.OptionsJson), signIn.State));
        var withoutState = await Command<SignInWithPasskeyCommand, SignInOutcome>(new SignInWithPasskeyCommand(Host, "kein JSON", ""));

        // Assert
        Assert.Equal([AccountError.PasskeyFailed], forBert.Errors);
        Assert.Equal(SignInStatus.PasskeyFailed, expired.Status);
        Assert.Equal(SignInStatus.PasskeyFailed, withoutState.Status);
    }

    [SqlFact]
    public async Task Ein_gesperrtes_Konto_kommt_auch_mit_Passkey_nicht_hinein()
    {
        // Arrange
        var anna = await RegisterConfirmed(Email, "Anna");
        await Add(anna, device, "MacBook");
        await Command<BlockAccountCommand, AccountResult>(new BlockAccountCommand(await Admin(), anna, Blocked: true));

        // Act
        var outcome = await SignIn(device);

        // Assert
        Assert.Equal((SignInStatus.Blocked, null), (outcome.Status, outcome.Account));
    }

    private async Task<string> WithRole(string role)
    {
        var anna = await RegisterConfirmed(Email, "Anna");
        await Command<SetRoleCommand, AccountResult>(new SetRoleCommand(await Admin(), anna, role, true));
        return anna;
    }

    private async Task<string> Admin() =>
        (await Command<EnsureAdminsCommand, EnsureAdminsResult>(new EnsureAdminsCommand([new AdminAccount("admin@example.org", "Admin")]))).UserIds[0];

    private async Task<PasskeyChallenge> CreationChallenge(string userId) =>
        (await Query<GetPasskeyCreationOptionsQuery, PasskeyChallenge?>(new GetPasskeyCreationOptionsQuery(userId, Host)))!;

    private Task<PasskeyChallenge> SignInChallenge() =>
        Query<GetPasskeySignInOptionsQuery, PasskeyChallenge>(new GetPasskeySignInOptionsQuery(Host));

    private async Task<AccountResult> Add(string userId, SoftwareAuthenticator authenticator, string name, bool withPasskey = true)
    {
        var challenge = await CreationChallenge(userId);
        return await Command<AddPasskeyCommand, AccountResult>(new AddPasskeyCommand(userId, withPasskey, Host, authenticator.Create(challenge.OptionsJson), challenge.State, name, PasskeysPath));
    }

    private async Task<SignInOutcome> SignIn(SoftwareAuthenticator authenticator)
    {
        var challenge = await SignInChallenge();
        return await Command<SignInWithPasskeyCommand, SignInOutcome>(new SignInWithPasskeyCommand(Host, authenticator.Get(challenge.OptionsJson), challenge.State));
    }

    private Task<SignInOutcome> SignInWithPassword() => Command<SignInCommand, SignInOutcome>(new SignInCommand(Email, Password));

    private Task<AccountResult> Remove(string userId, string passkeyId, bool withPasskey = true) => Command<RemovePasskeyCommand, AccountResult>(new RemovePasskeyCommand(userId, withPasskey, passkeyId));

    private async Task<IReadOnlyList<string>> IdsOf(string userId) =>
        [.. (await Query<GetPasskeysQuery, AccountPasskeys>(new GetPasskeysQuery(userId))).Items.Select(p => p.Id)];
}
