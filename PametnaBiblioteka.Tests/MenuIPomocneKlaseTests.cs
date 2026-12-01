using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Helpers;
using PametnaBiblioteka.Menus;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

// Konzolni ulaz/izlaz je globalan: ovi testovi ne smiju se izvrsavati paralelno.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace PametnaBiblioteka.Tests;

public class MenuIPomocneKlaseTests
{
    // Svaki test pamti i na kraju vraca originalni konzolni ulaz/izlaz.
    // Dodajemo nekoliko zavrsnih nula kako meni ne bi ostao otvoren.
    private static string IzvrsiKonzolu(Action akcija, params string[] ulazi)
    {
        TextReader stariUlaz = Console.In;
        TextWriter stariIzlaz = Console.Out;
        string skripta = string.Join(Environment.NewLine,
            ulazi.Concat(new[] { "0", "0", "0", "0" })) + Environment.NewLine;

        using var noviUlaz = new StringReader(skripta);
        using var noviIzlaz = new StringWriter();

        try
        {
            Console.SetIn(noviUlaz);
            Console.SetOut(noviIzlaz);
            akcija();
            return noviIzlaz.ToString();
        }
        finally
        {
            Console.SetIn(stariUlaz);
            Console.SetOut(stariIzlaz);
        }
    }

    private static (BibliotekaPodaci podaci, KorisnikService korisnici,
        KnjigaService knjige, PosudbaService posudbe) Pripremi()
    {
        var podaci = new BibliotekaPodaci();
        return (podaci, new KorisnikService(podaci),
            new KnjigaService(podaci), new PosudbaService(podaci));
    }

    [Fact]
    public void KorisniciMeni_PotpuniTokRegistracijaPretragaIzmjenaUlogaBrisanje()
    {
        var s = Pripremi();
        var meni = new KorisniciMeni(s.korisnici);
        string tekst = IzvrsiKonzolu(meni.Pokreni,
            "1", "Amar", "Hodzic", "amar@example.com", "",
            "2", "",
            "3", "Amar", "",
            "4", "1", "Emir", "", "", "",
            "5", "1", "2", "",
            "6", "1", "DA", "",
            "0");

        Assert.Empty(s.korisnici.SviKorisnici());
        Assert.Contains("Uspjesno registrovan korisnik", tekst);
        Assert.Contains("Podaci su uspjesno azurirani", tekst);
        Assert.Contains("Uloga je uspjesno promijenjena", tekst);
        Assert.Contains("Korisnik je uspjesno obrisan", tekst);
    }

    [Fact]
    public void KorisniciMeni_NepostojeciKorisnikPraznaListaINeispravnaOpcija()
    {
        var s = Pripremi();
        string tekst = IzvrsiKonzolu(new KorisniciMeni(s.korisnici).Pokreni,
            "2", "",
            "3", "Nepostoji", "",
            "4", "999", "",
            "5", "1", "9", "",
            "6", "999", "",
            "99", "",
            "0");

        Assert.Contains("Nema pronadjenih korisnika", tekst);
        Assert.Contains("Korisnik ne postoji", tekst);
        Assert.Contains("Nepostojeca uloga", tekst);
        Assert.Contains("Nepostojeca opcija", tekst);
    }

    [Fact]
    public void KorisniciMeni_BrisanjeBezPotvrdeNeBriseKorisnika()
    {
        var s = Pripremi();
        s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        string tekst = IzvrsiKonzolu(new KorisniciMeni(s.korisnici).Pokreni,
            "6", "1", "NE", "",
            "5", "1", "1", "",
            "0");

        Assert.Single(s.korisnici.SviKorisnici());
        Assert.Equal(Uloga.Clan, s.korisnici.NadjiPoId(1)!.UlogaKorisnika);
        Assert.Contains("Brisanje otkazano", tekst);
    }

    [Fact]
    public void KorisniciMeni_PogresnaRegistracijaPrikazujeGresku()
    {
        var s = Pripremi();
        string tekst = IzvrsiKonzolu(new KorisniciMeni(s.korisnici).Pokreni,
            "1", "X", "Hodzic", "test@example.com", "", "0");
        Assert.Contains("Greska:", tekst);
        Assert.Empty(s.korisnici.SviKorisnici());
    }

    [Fact]
    public void KnjigeMeni_DodavanjePretragaAzuriranjeIBrisanje()
    {
        var s = Pripremi();
        string tekst = IzvrsiKonzolu(new KnjigeMeni(s.knjige).Pokreni,
            "1", "Prva knjiga", "Neki autor", "Roman", "2", "",
            "2", "",
            "3", "Roman", "",
            "4", "1", "Nova knjiga", "", "", "3", "",
            "5", "1", "DA", "",
            "0");

        Assert.Empty(s.knjige.SveKnjige());
        Assert.Contains("Knjiga je uspjesno dodana", tekst);
        Assert.Contains("Knjiga je uspjesno azurirana", tekst);
        Assert.Contains("Knjiga je uspjesno obrisana", tekst);
    }

    [Fact]
    public void KnjigeMeni_PraznoNepostojecaKnjigaINeispravanUnos()
    {
        var s = Pripremi();
        string tekst = IzvrsiKonzolu(new KnjigeMeni(s.knjige).Pokreni,
            "2", "",
            "3", "Nepostoji", "",
            "4", "999", "",
            "5", "999", "",
            "1", "Test naslov", "Neki autor", "Roman", "0", "",
            "99", "",
            "0");

        Assert.Contains("Nema pronadjenih knjiga", tekst);
        Assert.Contains("Knjiga ne postoji", tekst);
        Assert.Contains("Greska:", tekst);
        Assert.Contains("Nepostojeca opcija", tekst);
    }

    [Fact]
    public void KnjigeMeni_OtkazivanjeBrisanjaIZadrzavanjePodataka()
    {
        var s = Pripremi();
        s.knjige.DodajKnjigu("Knjiga", "Neki autor", "Roman", 3);
        string tekst = IzvrsiKonzolu(new KnjigeMeni(s.knjige).Pokreni,
            "5", "1", "NE", "",
            "4", "1", "", "", "", "", "",
            "0");

        Assert.Single(s.knjige.SveKnjige());
        Assert.Equal(3, s.knjige.NadjiPoId(1)!.DostupnoPrimjeraka);
        Assert.Contains("Brisanje otkazano", tekst);
    }

    [Fact]
    public void PosudbeMeni_PotpuniTokPosudbaPrikazVracanjeHistorijaKazna()
    {
        var s = Pripremi();
        s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        s.knjige.DodajKnjigu("Knjiga", "Neki autor", "Roman", 2);

        string tekst = IzvrsiKonzolu(
            new PosudbeMeni(s.posudbe, s.korisnici, s.knjige).Pokreni,
            "1", "1", "1", "",
            "3", "",
            "4", "",
            "2", "1", "",
            "3", "",
            "4", "",
            "5", "",
            "0");

        Assert.Single(s.posudbe.HistorijaPosudbi());
        Assert.Empty(s.posudbe.AktivnePosudbe());
        Assert.Equal(2, s.knjige.NadjiPoId(1)!.DostupnoPrimjeraka);
        Assert.Contains("Status: Aktivna", tekst);
        Assert.Contains("Status: Vracena", tekst);
        Assert.Contains("Knjiga je uspjesno vracena", tekst);
        Assert.Contains("Dani kasnjenja: 6", tekst);
    }

    [Fact]
    public void PosudbeMeni_GreskePraznaHistorijaINepostojecaOpcija()
    {
        var s = Pripremi();
        s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");

        string tekst = IzvrsiKonzolu(
            new PosudbeMeni(s.posudbe, s.korisnici, s.knjige).Pokreni,
            "2", "999", "",
            "1", "1", "999", "",
            "4", "",
            "3", "",
            "99", "",
            "0");

        Assert.Contains("Greska:", tekst);
        Assert.Contains("Nema evidentiranih posudbi", tekst);
        Assert.Contains("Nepostojeca opcija", tekst);
    }

    [Fact]
    public void PosudbeMeni_PripisujeNepoznateVezeAkoPodaciNisuKonzistentni()
    {
        var s = Pripremi();
        s.podaci.Posudbe.Add(new Posudba
        {
            Id = 7,
            KorisnikId = 999,
            KnjigaId = 999,
            DatumPosudbe = DateTime.Today.AddDays(-20)
        });
        string tekst = IzvrsiKonzolu(
            new PosudbeMeni(s.posudbe, s.korisnici, s.knjige).Pokreni,
            "3", "", "0");

        Assert.Contains("Nepoznat korisnik", tekst);
        Assert.Contains("Nepoznata knjiga", tekst);
        Assert.Contains("Trenutna kazna", tekst);
    }

    [Fact]
    public void PreporukeMeni_PraviPrijedlogeIzHistorijePosudbi()
    {
        var s = Pripremi();
        s.korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        s.knjige.DodajKnjigu("Posudjena knjiga", "Neki autor", "Roman", 1);
        s.knjige.DodajKnjigu("Novi roman", "Drugi autor", "Roman", 2);
        s.posudbe.PosudiKnjigu(1, 1);

        var meni = new PreporukeMeni(new PreporukaService(s.podaci), s.korisnici);
        string tekst = IzvrsiKonzolu(meni.Pokreni, "1", "1", "", "0");

        Assert.Contains("Novi roman", tekst);
        Assert.Contains("Razlog: Zanr je posudjivan 1 puta", tekst);
    }

    [Fact]
    public void PreporukeMeni_BezHistorijeIPrijavaNepostojecegKorisnika()
    {
        var s = Pripremi();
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
