using FNF.Launcher.Models;
using FNF.Launcher.Util;

namespace FNF.Launcher.Core.Tests;

public class LocTests
{
    [Fact]
    public void AmbasTablas_TienenExactamenteLasMismasClaves()
    {
        var es = Loc.GetTable("es");
        var en = Loc.GetTable("en");

        Assert.NotEmpty(es);
        Assert.NotEmpty(en);

        var missingInEn = es.Keys.Where(k => !en.ContainsKey(k)).ToList();
        var missingInEs = en.Keys.Where(k => !es.ContainsKey(k)).ToList();

        Assert.True(missingInEn.Count == 0, $"Claves sin traducción en 'en': {string.Join(", ", missingInEn)}");
        Assert.True(missingInEs.Count == 0, $"Claves sin traducción en 'es': {string.Join(", ", missingInEs)}");
    }

    [Theory]
    [InlineData("es")]
    [InlineData("en")]
    public void NingunaTraducciónEstáVacia(string lang)
    {
        Assert.All(Loc.GetTable(lang).Values, value => Assert.False(string.IsNullOrWhiteSpace(value)));
    }

    [Fact]
    public void ClaveInexistente_DevuelveLaPropiaClave()
        => Assert.Equal("clave.inexistente.para.tests", Loc.L("clave.inexistente.para.tests"));

    [Fact]
    public void FormateaLosArgumentos()
    {
        Loc.SetLanguage("es");
        Assert.StartsWith("Actual: /x", Loc.L("settings.current", "/x"));
    }

    [Fact]
    public void CambiaElIdiomaYRechazaValoresInválidos()
    {
        Loc.SetLanguage("en");
        Assert.Equal("en", Loc.Lang);

        Loc.SetLanguage("fr"); // inválido: no cambia
        Assert.Equal("en", Loc.Lang);

        Loc.SetLanguage("es");
        Assert.Equal("es", Loc.Lang);
    }

    [Fact]
    public void NotaDeEngine_SeTraduce()
    {
        var engine = BuiltInEngines.All.First(e => e.Id == "kade");
        Loc.SetLanguage("en");
        try
        {
            Assert.StartsWith("Upstream publishes no Linux builds", Loc.L(engine.NoteKey!));
        }
        finally
        {
            Loc.SetLanguage("es");
        }
    }
}