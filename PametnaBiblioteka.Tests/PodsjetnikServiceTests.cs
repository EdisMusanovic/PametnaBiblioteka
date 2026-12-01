using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Menus;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class PodsjetnikServiceTests
{
    private static readonly DateTime Datum = new DateTime(2026, 12, 1);

    private static (BibliotekaPodaci podaci, PodsjetnikService servis, Posudba posudba)
        Pripremi(int danaDoRoka = 3, IStatusRezervacijaZaPodsjetnik? rezervacije = null)
    {
        var podaci = new BibliotekaPodaci();
        podaci.Korisnici.Add(new Korisnik { Id = 1, Ime = "Emina", Prezime = "Z", Email = "emina@example.com" });
        podaci.Knjige.Add(new Knjiga { Id = 1, Naslov = "Dervis i smrt", Autor = "Mesa Selimovic", Zanr = "Roman", UkupnoPrimjeraka = 2, DostupnoPrimjeraka = 1 });
        var posudba = new Posudba
        {
            Id = 1, KorisnikId = 1, KnjigaId = 1,
            DatumPosudbe = Datum.AddDays(danaDoRoka - 14)
        };
        podaci.Posudbe.Add(posudba);
        return (podaci, new PodsjetnikService(podaci, () => Datum, rezervacije), posudba);
    }

    [Theory]
    [InlineData(3, VrstaPodsjetnika.TriDanaPrije, "za 3 dana")]
    [InlineData(1, VrstaPodsjetnika.DanPrije, "sutra")]
    [InlineData(0, VrstaPodsjetnika.DanIsteka, "Danas istice")]
    [InlineData(-1, VrstaPodsjetnika.Kasnjenje, "istekao je prije 1 dana")]
    [InlineData(-5, VrstaPodsjetnika.Kasnjenje, "istekao je prije 5 dana")]
    public void IspravnaVrstaPodsjetnika(int danaDoRoka, VrstaPodsjetnika ocekivana, string tekst)
    {
        var s = Pripremi(danaDoRoka);
        var p = Assert.Single(s.servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Equal(ocekivana, p.Vrsta);
        Assert.Contains(tekst, p.Poruka);
        Assert.Equal(1, p.PosudbaId);
        Assert.Equal(1, p.KorisnikId);
        Assert.False(p.Procitan);
        Assert.Equal(Datum, p.DatumSlanja);
    }

    [Theory]
    [InlineData(14)]
    [InlineData(4)]
    [InlineData(2)]
    public void NeSaljePrijePlaniranihDana(int danaDoRoka)
    {
        var s = Pripremi(danaDoRoka);
        Assert.Empty(s.servis.ProvjeriIPosaljiPodsjetnike());
    }

    [Fact]
    public void NeSaljeZaVracenuKnjigu()
    {
        var s = Pripremi();
        s.posudba.DatumVracanja = Datum.AddDays(-1);
        Assert.Empty(s.servis.ProvjeriIPosaljiPodsjetnike());
    }

    [Fact]
    public void NeSaljeDvaputIstogDana()
    {
        var s = Pripremi();
        Assert.Single(s.servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Empty(s.servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Single(s.servis.SviPodsjetnici());
    }

    [Fact]
    public void PonovoSaljeSljedeciDanKadaJeRokIstekao()
    {
        var podaci = Pripremi(-1);
        DateTime trenutniDatum = Datum;
        var servis = new PodsjetnikService(podaci.podaci, () => trenutniDatum);
        Assert.Single(servis.ProvjeriIPosaljiPodsjetnike());
        trenutniDatum = trenutniDatum.AddDays(1);
        Assert.Single(servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Equal(2, servis.SviPodsjetnici().Count);
    }

    [Fact]
    public void ProcitanPodsjetnikViseNijeNeprocitan()
    {
        var s = Pripremi();
        var p = Assert.Single(s.servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Equal(1, s.servis.BrojNeprocitanih(1));
        s.servis.OznaciProcitanim(p.Id);
        Assert.Equal(0, s.servis.BrojNeprocitanih(1));
        Assert.True(p.Procitan);
    }

    [Fact]
    public void OznacavanjeProcitanimJeIdempotentno()
    {
        var s = Pripremi();
        var p = Assert.Single(s.servis.ProvjeriIPosaljiPodsjetnike());
        s.servis.OznaciProcitanim(p.Id);
        s.servis.OznaciProcitanim(p.Id);
        Assert.True(p.Procitan);
    }

    [Fact]
    public void PodsjetnikNepravilnogIdSeOdbija()
    {
        var s = Pripremi();
        Assert.Throws<ArgumentException>(() => s.servis.OznaciProcitanim(0));
        Assert.Throws<KeyNotFoundException>(() => s.servis.OznaciProcitanim(100));
    }

    [Fact]
    public void NepravilanKorisnikSeOdbija()
    {
        var s = Pripremi();
        Assert.Throws<ArgumentException>(() => s.servis.PodsjetniciKorisnika(-1));
        Assert.Throws<KeyNotFoundException>(() => s.servis.PodsjetniciKorisnika(100));
    }

    [Fact]
    public void PorukaSadrziNaslovIRok()
    {
        var s = Pripremi();
        var p = Assert.Single(s.servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Contains("Dervis i smrt", p.Poruka);
        Assert.Contains("04.12.2026.", p.Poruka);
        Assert.Contains("Emina:", p.Poruka);
    }

    [Fact]
    public void BezKorisnikaNemaPodsjetnika()
    {
        var s = Pripremi();
        s.podaci.Korisnici.Clear();
        Assert.Empty(s.servis.ProvjeriIPosaljiPodsjetnike());
    }

    [Fact]
    public void BezKnjigeNemaPodsjetnika()
    {
        var s = Pripremi();
        s.podaci.Knjige.Clear();
        Assert.Empty(s.servis.ProvjeriIPosaljiPodsjetnike());
    }

    [Fact]
    public void BezPosudbiNemaPodsjetnika()
    {
        var s = Pripremi();
        s.podaci.Posudbe.Clear();
        Assert.Empty(s.servis.ProvjeriIPosaljiPodsjetnike());
    }

    [Fact]
    public void SvakaPosudbaDobijaSvojPodsjetnik()
    {
        var s = Pripremi();
        s.podaci.Posudbe.Add(new Posudba
        {
            Id = 2, KorisnikId = 1, KnjigaId = 1,
            DatumPosudbe = Datum.AddDays(-11)
        });
        var rezultat = s.servis.ProvjeriIPosaljiPodsjetnike();
        Assert.Equal(2, rezultat.Count);
        Assert.Equal(new[] { 1, 2 }, rezultat.Select(p => p.Id));
    }

    [Fact]
    public void FiltriraPodsjetnikePoKorisniku()
    {
        var s = Pripremi();
        s.podaci.Korisnici.Add(new Korisnik { Id = 2, Ime = "Dino", Prezime = "H" });
        s.podaci.Posudbe.Add(new Posudba
        {
            Id = 2, KorisnikId = 2, KnjigaId = 1,
            DatumPosudbe = Datum.AddDays(-11)
        });
        s.servis.ProvjeriIPosaljiPodsjetnike();
        Assert.Single(s.servis.PodsjetniciKorisnika(1));
        Assert.Single(s.servis.PodsjetniciKorisnika(2));
        Assert.Equal(2, s.servis.SviPodsjetnici().Count);
    }

    [Fact]
    public void EvidentiraRokNakonPosudbe()
    {
        var s = Pripremi();
        s.servis.EvidentirajRok(s.posudba);
        s.servis.EvidentirajRok(s.posudba);
        Assert.Equal(1, s.servis.BrojEvidentiranihRokova);
    }

    [Fact]
    public void OdbijaNeispravnuPosudbuKodEvidentiranja()
    {
        var s = Pripremi();
        Assert.Throws<ArgumentNullException>(() => s.servis.EvidentirajRok(null!));
        Assert.Throws<ArgumentException>(() => s.servis.EvidentirajRok(new Posudba { Id = 0 }));
    }

    [Fact]
    public void PosudbaServiceAutomatskiEvidentiraRok()
    {
        var podaci = new BibliotekaPodaci();
        var korisnici = new KorisnikService(podaci);
        var knjige = new KnjigaService(podaci);
        var korisnik = korisnici.RegistrujKorisnika("Emina", "Zalic", "emina@example.com");
        var knjiga = knjige.DodajKnjigu("Prva", "Autor", "Roman", 2);
        var podsjetnici = new PodsjetnikService(podaci, () => Datum);
        var posudbe = new PosudbaService(podaci, podsjetnici);
        posudbe.PosudiKnjigu(korisnik.Id, knjiga.Id);
        Assert.Equal(1, podsjetnici.BrojEvidentiranihRokova);
    }

    [Fact]
    public void BezUspjesnePosudbeNemaEvidentiranogRoka()
    {
        var podaci = new BibliotekaPodaci();
        var podsjetnici = new PodsjetnikService(podaci, () => Datum);
        var posudbe = new PosudbaService(podaci, podsjetnici);
        Assert.Throws<KeyNotFoundException>(() => posudbe.PosudiKnjigu(1, 1));
        Assert.Equal(0, podsjetnici.BrojEvidentiranihRokova);
    }

    [Fact]
    public void KonstruktorOdbijaNullPodatke()
    {
        Assert.Throws<ArgumentNullException>(() => new PodsjetnikService(null!));
        Assert.Throws<ArgumentNullException>(() => new PodsjetniciMeni(null!));
    }
}
