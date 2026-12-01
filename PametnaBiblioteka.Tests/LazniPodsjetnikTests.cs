using System;
using System.Collections.Generic;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class LazniPodsjetnikTests
{
    // FAKE: simulira buduci Eminin modul, bez slanja emaila.
    private sealed class LazniPodsjetnik : IPodsjetnikRokaVracanja
    {
        public List<Posudba> EvidentiranePosudbe { get; } = new();

        public void EvidentirajRok(Posudba posudba)
        {
            EvidentiranePosudbe.Add(posudba);
        }
    }

    [Fact]
    public void NakonPreuzimanjaRezervacijeLazniPodsjetnikDobijaRokVracanja()
    {
        var podaci = new BibliotekaPodaci();
        var korisnici = new KorisnikService(podaci);
        var knjige = new KnjigaService(podaci);
        var rezervacije = new RezervacijaService(podaci);
        var fake = new LazniPodsjetnik();
        var posudbe = new PosudbaService(podaci, fake);

        var korisnik = korisnici.RegistrujKorisnika("Dino", "Hodzic", "dino@example.com");
        var knjiga = knjige.DodajKnjigu("Roman", "Autor", "Roman", 1);
        var rezervacija = rezervacije.RezervisiKnjigu(korisnik.Id, knjiga.Id);

        var posudba = posudbe.PosudiKnjigu(korisnik.Id, knjiga.Id);

        var evidentirana = Assert.Single(fake.EvidentiranePosudbe);
        Assert.Same(posudba, evidentirana);
        Assert.Equal(posudba.DatumPosudbe.AddDays(14), evidentirana.RokVracanja);
        Assert.Equal(StatusRezervacije.Iskoristena, rezervacija.Status);
    }

    [Fact]
    public void OdbijenaPosudbaNePozivaLazniPodsjetnik()
    {
        var podaci = new BibliotekaPodaci();
        var korisnici = new KorisnikService(podaci);
        var knjige = new KnjigaService(podaci);
        var rezervacije = new RezervacijaService(podaci);
        var fake = new LazniPodsjetnik();
        var posudbe = new PosudbaService(podaci, fake);

        var vlasnik = korisnici.RegistrujKorisnika("Dino", "Hodzic", "dino@example.com");
        var drugi = korisnici.RegistrujKorisnika("Emir", "Basic", "emir@example.com");
        var knjiga = knjige.DodajKnjigu("Roman", "Autor", "Roman", 1);
        rezervacije.RezervisiKnjigu(vlasnik.Id, knjiga.Id);

        Assert.Throws<InvalidOperationException>(() => posudbe.PosudiKnjigu(drugi.Id, knjiga.Id));
        Assert.Empty(fake.EvidentiranePosudbe);
        Assert.Empty(podaci.Posudbe);
    }
}
