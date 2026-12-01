s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
var meni = new PreporukeMeni(new PreporukaService(s.podaci), s.korisnici);
string tekst = IzvrsiKonzolu(meni.Pokreni,
    "1", "1", "",
    "1", "999", "",
    "9", "",
    "0");

Assert.Contains("Trenutno nema personalizovanih preporuka", tekst);
Assert.Contains("Greska: Korisnik ne postoji", tekst);
Assert.Contains("Nepostojeca opcija", tekst);
    }

    [Fact]
public void PocetniPodaci_UcitavaTriKorisnikaITriKnjige()
{
    var s = Pripremi();
    PocetniPodaci.Ucitaj(s.korisnici, s.knjige);
    Assert.Equal(3, s.korisnici.SviKorisnici().Count);
    Assert.Equal(3, s.knjige.SveKnjige().Count);
    Assert.Equal("Na Drini ćuprija", s.knjige.SveKnjige()[0].Naslov);
}

[Theory]
[InlineData("-1")]
[InlineData("abc")]
[InlineData("0")]
public void Konzola_OdbijaNepozitivanIliNenumerickiBroj(string unos)
{
    IzvrsiKonzolu(() =>
        Assert.Throws<ArgumentException>(() =>
            Konzola.UnesiPozitivanBroj("ID: ")), unos);
}

[Fact]
public void Konzola_CitaPozitivanBrojIMozeZadrzatiPostojecuVrijednost()
{
    string tekst = IzvrsiKonzolu(() =>
    {
        Assert.Equal(3, Konzola.UnesiPozitivanBroj("ID: "));
        Assert.Equal("Stari naslov",
            Konzola.ProcitajNovuVrijednost("Naslov", "Stari naslov"));
        Assert.Equal("Novi autor",
            Konzola.ProcitajNovuVrijednost("Autor", "Stari autor"));
        Assert.Equal(4, Konzola.ProcitajNoviUkupniBroj(4));
        Assert.Equal(8, Konzola.ProcitajNoviUkupniBroj(4));
    }, "3", "", "Novi autor", "", "8");
    Assert.Contains("ID:", tekst);
}

[Fact]
public void Konzola_PotvrdaBrisanjaIFormatiranjeNovca()
{
    IzvrsiKonzolu(() =>
    {
        Assert.False(Konzola.PotvrdiBrisanje());
        Assert.True(Konzola.PotvrdiBrisanje());
    }, "NE", "da");
    Assert.Equal("3,50", Konzola.FormatirajNovac(3.5m));
}

[Fact]
public void Konzola_ObradjujeSveTriPredvidjeneVrsteGresaka()
{
    string tekst = IzvrsiKonzolu(() =>
    {
        Konzola.IzvrsiSigurno(() => throw new ArgumentException("ARG"));
        Konzola.IzvrsiSigurno(() => throw new InvalidOperationException("INV"));
        Konzola.IzvrsiSigurno(() => throw new KeyNotFoundException("KEY"));
    });
    Assert.Contains("Greska: ARG", tekst);
    Assert.Contains("Greska: INV", tekst);
    Assert.Contains("Greska: KEY", tekst);
}

[Fact]
public void RezervacijeMeni_RezervacijaPrikazOtkazivanjeIHistorija()
{
    var s = Pripremi();
    s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
    s.knjige.DodajKnjigu("Knjiga", "Neki autor", "Roman", 2);
    var rezervacije = new RezervacijaService(s.podaci);
    string tekst = IzvrsiKonzolu(
        new RezervacijeMeni(rezervacije, s.korisnici, s.knjige).Pokreni,
        "1", "1", "1", "",
        "2", "",
        "5", "1", "",
        "3", "1", "DA", "",
        "4", "",
        "2", "",
        "0");

    Assert.Single(rezervacije.SveRezervacije());
    Assert.Empty(rezervacije.AktivneRezervacije());
    Assert.Equal(StatusRezervacije.Otkazana, rezervacije.SveRezervacije()[0].Status);
    Assert.Contains("Rezervacija uspjesna", tekst);
    Assert.Contains("Rezervacija je otkazana", tekst);
    Assert.Contains("Status: Otkazana", tekst);
    Assert.Contains("Slobodni primjerci", tekst);
}

[Fact]
public void RezervacijeMeni_PraznaListaGreskeIOdbijenaPotvrda()
{
    var s = Pripremi();
    s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
    s.knjige.DodajKnjigu("Knjiga", "Neki autor", "Roman", 1);
    var rezervacije = new RezervacijaService(s.podaci);
    string tekst = IzvrsiKonzolu(
        new RezervacijeMeni(rezervacije, s.korisnici, s.knjige).Pokreni,
        "2", "",
        "1", "1", "999", "",
        "1", "1", "1", "",
        "1", "1", "1", "",
        "3", "1", "NE", "",
        "7", "",
        "0");

    Assert.Single(rezervacije.AktivneRezervacije());
    Assert.Contains("Nema rezervacija za prikaz", tekst);
    Assert.Contains("Greska:", tekst);
    Assert.Contains("Otkazivanje nije potvrdjeno", tekst);
    Assert.Contains("Nepostojeca opcija", tekst);
}

[Fact]
public void RezervacijeMeni_RazlikujeVracenuIstecenuIIskoristenu()
{
    var s = Pripremi();
    s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
    s.knjige.DodajKnjigu("Knjiga", "Neki autor", "Roman", 2);
    var rezervacije = new RezervacijaService(s.podaci);
    var r = rezervacije.RezervisiKnjigu(1, 1);
    s.posudbe.PosudiKnjigu(1, 1);
    string tekst = IzvrsiKonzolu(
        new RezervacijeMeni(rezervacije, s.korisnici, s.knjige).Pokreni,
        "4", "", "0");
    Assert.Equal(StatusRezervacije.Iskoristena, r.Status);
    Assert.Contains("Status: Iskoristena", tekst);
}
}
