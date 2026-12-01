using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class RezervacijaServiceTests
{
    private static (BibliotekaPodaci podaci, RezervacijaService rezervacije,
        KorisnikService korisnici, KnjigaService knjige,
        PosudbaService posudbe) Pripremi(int primjerci = 2)
    {
        var podaci = new BibliotekaPodaci();
        var korisnici = new KorisnikService(podaci);
        var knjige = new KnjigaService(podaci);
        var posudbe = new PosudbaService(podaci);
        korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        korisnici.RegistrujKorisnika("Lejla", "Kovac", "lejla@example.com");
        korisnici.RegistrujKorisnika("Emir", "Basic", "emir@example.com");
        knjige.DodajKnjigu("Knjiga", "Autor", "Roman", primjerci);
        return (podaci, new RezervacijaService(podaci), korisnici, knjige, posudbe);
    }

    [Fact]
    public void KreiraRezervacijuSJedinstvenimIdjemIPravilnimDatumom()
    {
        var s = Pripremi();
        var prva = s.rezervacije.RezervisiKnjigu(1, 1);
        var druga = s.rezervacije.RezervisiKnjigu(2, 1);
        Assert.Equal(1, prva.Id);
        Assert.Equal(2, druga.Id);
        Assert.Equal(1, prva.KorisnikId);
        Assert.Equal(1, prva.KnjigaId);
        Assert.Equal(DateTime.Today, prva.DatumRezervacije);
        Assert.Equal(DateTime.Today.AddDays(7), prva.DatumIsteka);
        Assert.Equal(StatusRezervacije.Aktivna, prva.Status);
    }

    [Fact]
    public void RezervacijaNeSmanjujeFizickiBrojPrimjeraka()
    {
        var s = Pripremi(3);
        s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.Equal(3, s.knjige.NadjiPoId(1)!.DostupnoPrimjeraka);
        Assert.Equal(2, s.rezervacije.SlobodniPrimjerci(1));
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 1)]
    [InlineData(3, 2)]
    [InlineData(5, 4)]
    public void SlobodniPrimjerciNakonJedneRezervacije(int ukupno, int ocekivano)
    {
        var s = Pripremi(ukupno);
        s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.Equal(ocekivano, s.rezervacije.SlobodniPrimjerci(1));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    public void NeispravniIdjeviSeOdbijaju(int korisnikId, int knjigaId)
    {
        var s = Pripremi();
        Assert.Throws<ArgumentException>(() =>
            s.rezervacije.RezervisiKnjigu(korisnikId, knjigaId));
        Assert.Empty(s.podaci.Rezervacije);
    }

    [Fact]
    public void NepostojeciKorisnikSeOdbija()
    {
        var s = Pripremi();
        Assert.Throws<KeyNotFoundException>(() => s.rezervacije.RezervisiKnjigu(999, 1));
    }

    [Fact]
    public void NepostojecaKnjigaSeOdbija()
    {
        var s = Pripremi();
        Assert.Throws<KeyNotFoundException>(() => s.rezervacije.RezervisiKnjigu(1, 999));
        Assert.Throws<KeyNotFoundException>(() => s.rezervacije.SlobodniPrimjerci(999));
    }

    [Fact]
    public void IstaAktivnaRezervacijaSeNeMozeNapravitiDvaput()
    {
        var s = Pripremi(2);
        s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.Throws<InvalidOperationException>(() => s.rezervacije.RezervisiKnjigu(1, 1));
        Assert.Single(s.rezervacije.AktivneRezervacije());
    }

    [Fact]
    public void RazlicitiKorisniciMoguRezervisatiAkoImaPrimjeraka()
    {
        var s = Pripremi(2);
        s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.RezervisiKnjigu(2, 1);
        Assert.Equal(2, s.rezervacije.AktivneRezervacije().Count);
        Assert.Equal(0, s.rezervacije.SlobodniPrimjerci(1));
    }

    [Fact]
    public void OdbijaRezervacijuKadNemaSlobodnihPrimjeraka()
    {
        var s = Pripremi(1);
        s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.Throws<InvalidOperationException>(() => s.rezervacije.RezervisiKnjigu(2, 1));
        Assert.Single(s.rezervacije.AktivneRezervacije());
    }

    [Fact]
    public void PosudjeniPrimjerakNijeDostupanZaRezervaciju()
    {
        var s = Pripremi(1);
        s.posudbe.PosudiKnjigu(1, 1);
        Assert.Equal(0, s.rezervacije.SlobodniPrimjerci(1));
        Assert.Throws<InvalidOperationException>(() => s.rezervacije.RezervisiKnjigu(2, 1));
    }

    [Fact]
    public void OtkazivanjeOslobadjaPrimjerakZaNovuRezervaciju()
    {
        var s = Pripremi(1);
        var r = s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.OtkaziRezervaciju(r.Id);
        Assert.Equal(StatusRezervacije.Otkazana, r.Status);
        Assert.Empty(s.rezervacije.AktivneRezervacije());
        Assert.Single(s.rezervacije.SveRezervacije());
        s.rezervacije.RezervisiKnjigu(2, 1);
        Assert.Single(s.rezervacije.AktivneRezervacije());
    }

    [Fact]
    public void IstomKorisnikuJeDozvoljenaNovaRezervacijaNakonOtkazivanja()
    {
        var s = Pripremi(1);
        var prva = s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.OtkaziRezervaciju(prva.Id);
        var druga = s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.NotEqual(prva.Id, druga.Id);
    }

    [Fact]
    public void NepostojecaRezervacijaSeNeMozeOtkazati()
    {
        var s = Pripremi();
        Assert.Throws<KeyNotFoundException>(() => s.rezervacije.OtkaziRezervaciju(12345));
    }

    [Fact]
    public void IstaRezervacijaSeNeMozeDvaputOtkazati()
    {
        var s = Pripremi();
        var r = s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.OtkaziRezervaciju(r.Id);
        Assert.Throws<InvalidOperationException>(() => s.rezervacije.OtkaziRezervaciju(r.Id));
    }

    [Fact]
    public void RezervacijaAutomatskiIsticeNakonRoka()
    {
        var s = Pripremi(1);
        var danas = new DateTime(2026, 6, 15);
        var servis = new RezervacijaService(s.podaci, () => danas);
        var r = servis.RezervisiKnjigu(1, 1);
        Assert.Equal(new DateTime(2026, 6, 22), r.DatumIsteka);
        danas = new DateTime(2026, 6, 23);
        Assert.Equal(1, servis.SlobodniPrimjerci(1));
        Assert.Equal(StatusRezervacije.Istekla, r.Status);
        Assert.Empty(servis.AktivneRezervacije());
    }

    [Fact]
    public void PosljednjegDanaRokaRezervacijaJeJosAktivna()
    {
        var s = Pripremi(1);
        var danas = new DateTime(2026, 6, 15);
        var servis = new RezervacijaService(s.podaci, () => danas);
        var r = servis.RezervisiKnjigu(1, 1);
        danas = new DateTime(2026, 6, 22);
        Assert.Equal(0, servis.SlobodniPrimjerci(1));
        Assert.Equal(StatusRezervacije.Aktivna, r.Status);
    }

    [Fact]
    public void MozeRezervisatiPonovoNakonIsteka()
    {
        var s = Pripremi(1);
        var danas = new DateTime(2026, 6, 15);
        var servis = new RezervacijaService(s.podaci, () => danas);
        var prva = servis.RezervisiKnjigu(1, 1);
        danas = danas.AddDays(8);
        var druga = servis.RezervisiKnjigu(1, 1);
        Assert.Equal(StatusRezervacije.Istekla, prva.Status);
        Assert.Equal(StatusRezervacije.Aktivna, druga.Status);
    }

    [Fact]
    public void NijeDozvoljenoOtkazatiIstekluRezervaciju()
    {
        var s = Pripremi(1);
        var danas = new DateTime(2026, 6, 15);
        var servis = new RezervacijaService(s.podaci, () => danas);
        var r = servis.RezervisiKnjigu(1, 1);
        danas = danas.AddDays(9);
        Assert.Throws<InvalidOperationException>(() => servis.OtkaziRezervaciju(r.Id));
    }

    [Fact]
    public void SveRezervacijeUkljucujeAktivneOtkazaneIIskoristene()
    {
        var s = Pripremi(3);
        var prva = s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.OtkaziRezervaciju(prva.Id);
        s.rezervacije.RezervisiKnjigu(2, 1);
        s.rezervacije.RezervisiKnjigu(3, 1);
        s.posudbe.PosudiKnjigu(3, 1);
        Assert.Equal(3, s.rezervacije.SveRezervacije().Count);
        Assert.Single(s.rezervacije.AktivneRezervacije());
        Assert.Equal(StatusRezervacije.Iskoristena, s.podaci.Rezervacije.Last().Status);
    }

    [Fact]
    public void TudjaRezervacijaStitiJediniPrimjerakOdPosudbe()
    {
        var s = Pripremi(1);
        s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.Throws<InvalidOperationException>(() => s.posudbe.PosudiKnjigu(2, 1));
        Assert.True(s.rezervacije.RezervisanaZaDrugog(1, 2));
        Assert.False(s.rezervacije.RezervisanaZaDrugog(1, 1));
    }

    [Fact]
    public void KorisnikMozePreuzetiVlastituRezervaciju()
    {
        var s = Pripremi(1);
        var r = s.rezervacije.RezervisiKnjigu(1, 1);
        var p = s.posudbe.PosudiKnjigu(1, 1);
        Assert.Equal(1, p.KorisnikId);
        Assert.Equal(StatusRezervacije.Iskoristena, r.Status);
        Assert.Equal(0, s.knjige.NadjiPoId(1)!.DostupnoPrimjeraka);
        Assert.Empty(s.rezervacije.AktivneRezervacije());
    }

    [Fact]
    public void SlobodanNerezervisanPrimjerakOstajeDostupanDrugima()
    {
        var s = Pripremi(2);
        s.rezervacije.RezervisiKnjigu(1, 1);
        Assert.False(s.rezervacije.RezervisanaZaDrugog(1, 2));
        s.posudbe.PosudiKnjigu(2, 1);
        Assert.Equal(1, s.knjige.NadjiPoId(1)!.DostupnoPrimjeraka);
        Assert.Equal(0, s.rezervacije.SlobodniPrimjerci(1));
        Assert.Throws<InvalidOperationException>(() => s.posudbe.PosudiKnjigu(3, 1));
    }

    [Fact]
    public void NepostojecaKnjigaNijeRezervisanaZaDrugog()
    {
        var s = Pripremi();
        Assert.False(s.rezervacije.RezervisanaZaDrugog(999, 1));
    }

    [Fact]
    public void NeMozesBrisatiKnjiguSaHistorijomRezervacija()
    {
        var s = Pripremi();
        var r = s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.OtkaziRezervaciju(r.Id);
        Assert.Throws<InvalidOperationException>(() => s.knjige.ObrisiKnjigu(1));
    }

    [Fact]
    public void NeMozesBrisatiKorisnikaSaHistorijomRezervacija()
    {
        var s = Pripremi();
        var r = s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.OtkaziRezervaciju(r.Id);
        Assert.Throws<InvalidOperationException>(() => s.korisnici.ObrisiKorisnika(1));
    }

    [Fact]
    public void InventarNeSmijeBitiSmanjenIspodAktivnihRezervacija()
    {
        var s = Pripremi(2);
        s.rezervacije.RezervisiKnjigu(1, 1);
        s.rezervacije.RezervisiKnjigu(2, 1);
        Assert.Throws<InvalidOperationException>(() =>
            s.knjige.AzurirajKnjigu(1, "Knjiga", "Autor", "Roman", 1));
    }

    [Fact]
    public void InventarSmijeBitiSmanjenAkoNeUgrozavaRezervacije()
    {
        var s = Pripremi(3);
        s.rezervacije.RezervisiKnjigu(1, 1);
        s.knjige.AzurirajKnjigu(1, "Novi naslov", "Autor", "Roman", 1);
        Assert.Equal(1, s.knjige.NadjiPoId(1)!.UkupnoPrimjeraka);
        Assert.Equal(0, s.rezervacije.SlobodniPrimjerci(1));
    }

    [Fact]
    public void KonstruktorOdbijaNullPodatke()
    {
        Assert.Throws<ArgumentNullException>(() => new RezervacijaService(null!));
    }
}
