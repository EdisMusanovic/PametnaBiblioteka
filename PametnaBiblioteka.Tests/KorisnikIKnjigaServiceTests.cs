using System;
using System.Collections.Generic;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class KorisnikIKnjigaServiceTests
{
    [Fact]
    public void RegistracijaDodjeljujeJedinstveneIdjeveIDefaultUlogu()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        var prvi = servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        var drugi = servis.RegistrujKorisnika("Lejla", "Kovac", "lejla@example.com");
        Assert.Equal(1, prvi.Id);
        Assert.Equal(2, drugi.Id);
        Assert.Equal(Uloga.Clan, prvi.UlogaKorisnika);
        Assert.Equal(2, servis.SviKorisnici().Count);
    }

    [Theory]
    [InlineData("1", "Kovac", "a@example.com")]
    [InlineData("Lejla", "Kovac", "nije-email")]
    [InlineData("", "Kovac", "a@example.com")]
    public void OdbijaNeispravneKorisnike(string ime, string prezime, string email)
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        Assert.Throws<ArgumentException>(() => servis.RegistrujKorisnika(ime, prezime, email));
        Assert.Empty(servis.SviKorisnici());
    }

    [Fact]
    public void NeDozvoljavaDupluEmailAdresu()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        Assert.Throws<InvalidOperationException>(() =>
            servis.RegistrujKorisnika("Emir", "Kovac", "AMAR@example.com"));
    }

    [Fact]
    public void PretragaKorisnikaNeRazlikujeVelikaSlova()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        Assert.Single(servis.PretraziKorisnike("hOD"));
        Assert.Single(servis.PretraziKorisnike("AMAR HODZIC"));
        Assert.Single(servis.PretraziKorisnike("EXAMPLE.COM"));
        Assert.Single(servis.PretraziKorisnike(""));
    }

    [Fact]
    public void AzuriranjeMijenjaPostojecegKorisnika()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        var k = servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        servis.AzurirajKorisnika(k.Id, "Emir", "Kovac", "emir@example.com");
        Assert.Equal("Emir", servis.NadjiPoId(k.Id)!.Ime);
        Assert.Equal("emir@example.com", k.Email);
    }

    [Fact]
    public void AzuriranjeNeDozvoljavaTudjiEmail()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        var a = servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        servis.RegistrujKorisnika("Lejla", "Kovac", "lejla@example.com");
        Assert.Throws<InvalidOperationException>(() =>
            servis.AzurirajKorisnika(a.Id, "Amar", "Hodzic", "lejla@example.com"));
        Assert.Equal("amar@example.com", a.Email);
    }

    [Fact]
    public void UlogaSeMijenjaIAkoJeIspravna()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        var k = servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        servis.PromijeniUlogu(k.Id, Uloga.Administrator);
        Assert.Equal(Uloga.Administrator, k.UlogaKorisnika);
        Assert.Throws<ArgumentException>(() => servis.PromijeniUlogu(k.Id, (Uloga)100));
    }

    [Fact]
    public void KorisnikSeMozeObrisatiAkoNemaPosudbi()
    {
        var servis = new KorisnikService(new BibliotekaPodaci());
        var k = servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        servis.ObrisiKorisnika(k.Id);
        Assert.Empty(servis.SviKorisnici());
        Assert.Throws<KeyNotFoundException>(() => servis.ObrisiKorisnika(k.Id));
    }

    [Fact]
    public void NeMozeSeObrisatiKorisnikSaHistorijom()
    {
        var podaci = new BibliotekaPodaci();
        var servis = new KorisnikService(podaci);
        var k = servis.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        podaci.Posudbe.Add(new Posudba { KorisnikId = k.Id, KnjigaId = 1 });
        Assert.Throws<InvalidOperationException>(() => servis.ObrisiKorisnika(k.Id));
    }

    [Fact]
    public void DodavanjeKnjigePostavljaDostupnePrimjerke()
    {
        var servis = new KnjigaService(new BibliotekaPodaci());
        var k = servis.DodajKnjigu("Naslov", "Autor", "Roman", 3);
        Assert.Equal(1, k.Id);
        Assert.Equal(3, k.UkupnoPrimjeraka);
        Assert.Equal(3, k.DostupnoPrimjeraka);
    }

    [Theory]
    [InlineData("", 2)]
    [InlineData("Naslov", 0)]
    [InlineData("Naslov", -2)]
    public void OdbijaNeispravnuKnjigu(string naslov, int primjerci)
    {
        var servis = new KnjigaService(new BibliotekaPodaci());
        Assert.Throws<ArgumentException>(() => servis.DodajKnjigu(naslov, "Autor", "Roman", primjerci));
    }

    [Fact]
    public void PretragaKnjigaRadiPoNaslovuAutoruIZanru()
    {
        var servis = new KnjigaService(new BibliotekaPodaci());
        servis.DodajKnjigu("Prokleta avlija", "Ivo Andric", "Roman", 2);
        Assert.Single(servis.PretraziKnjige("prokleta"));
        Assert.Single(servis.PretraziKnjige("ANDRIC"));
        Assert.Single(servis.PretraziKnjige("roman"));
        Assert.Single(servis.PretraziKnjige(""));
    }

    [Fact]
    public void AzuriranjeKnjigeCuvaposudjenePrimjerke()
    {
        var servis = new KnjigaService(new BibliotekaPodaci());
        var k = servis.DodajKnjigu("Naslov", "Autor", "Roman", 3);
        k.DostupnoPrimjeraka = 1; // 2 primjerka su posudjena
        servis.AzurirajKnjigu(k.Id, "Novi naslov", "Autor", "Roman", 5);
        Assert.Equal("Novi naslov", k.Naslov);
        Assert.Equal(5, k.UkupnoPrimjeraka);
        Assert.Equal(3, k.DostupnoPrimjeraka);
    }

    [Fact]
    public void AzuriranjeNeSmijeSmanjitiUkupnoIspodPosudjenog()
    {
        var servis = new KnjigaService(new BibliotekaPodaci());
        var k = servis.DodajKnjigu("Naslov", "Autor", "Roman", 3);
        k.DostupnoPrimjeraka = 1;
        Assert.Throws<InvalidOperationException>(() =>
            servis.AzurirajKnjigu(k.Id, "Naslov", "Autor", "Roman", 1));
        Assert.Equal(3, k.UkupnoPrimjeraka);
    }

    [Fact]
    public void BrisanjeKnjigeRadiAkoNemaPosudbi()
    {
        var servis = new KnjigaService(new BibliotekaPodaci());
        var k = servis.DodajKnjigu("Naslov", "Autor", "Roman", 1);
        servis.ObrisiKnjigu(k.Id);
        Assert.Empty(servis.SveKnjige());
        Assert.Throws<KeyNotFoundException>(() => servis.ObrisiKnjigu(k.Id));
    }

    [Fact]
    public void BrisanjeKnjigeSaHistorijomNijeDozvoljeno()
    {
        var podaci = new BibliotekaPodaci();
        var servis = new KnjigaService(podaci);
        var k = servis.DodajKnjigu("Naslov", "Autor", "Roman", 1);
        podaci.Posudbe.Add(new Posudba { KorisnikId = 1, KnjigaId = k.Id });
        Assert.Throws<InvalidOperationException>(() => servis.ObrisiKnjigu(k.Id));
    }
}
