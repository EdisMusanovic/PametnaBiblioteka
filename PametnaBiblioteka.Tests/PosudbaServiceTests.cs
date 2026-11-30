using System;
using System.Collections.Generic;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class PosudbaServiceTests
{
    private static (KorisnikService korisnici, KnjigaService knjige,
        PosudbaService posudbe, Korisnik korisnik, Knjiga knjiga) Pripremi(int primjerci = 1)
    {
        var podaci = new BibliotekaPodaci();
        var korisnici = new KorisnikService(podaci);
        var knjige = new KnjigaService(podaci);
        var posudbe = new PosudbaService(podaci);
        var korisnik = korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        var knjiga = knjige.DodajKnjigu("Naslov", "Autor", "Roman", primjerci);
        return (korisnici, knjige, posudbe, korisnik, knjiga);
    }

    [Fact]
    public void PosudbaSmanjujeDostupnePrimjerke()
    {
        var (_, _, servis, k, knjiga) = Pripremi(2);
        var posudba = servis.PosudiKnjigu(k.Id, knjiga.Id);
        Assert.Equal(1, posudba.Id);
        Assert.False(posudba.JeVracena);
        Assert.Equal(1, knjiga.DostupnoPrimjeraka);
        Assert.Equal(posudba.DatumPosudbe.AddDays(14), posudba.RokVracanja);
    }

    [Fact]
    public void NeMozePosuditiNedostupnuKnjigu()
    {
        var (_, _, servis, k, knjiga) = Pripremi();
        servis.PosudiKnjigu(k.Id, knjiga.Id);
        Assert.Throws<InvalidOperationException>(() => servis.PosudiKnjigu(k.Id, knjiga.Id));
        Assert.Equal(0, knjiga.DostupnoPrimjeraka);
    }

    [Fact]
    public void PosudbaNepostojecemKorisnikuIliKnjiziSeOdbija()
    {
        var (_, _, servis, k, knjiga) = Pripremi();
        Assert.Throws<KeyNotFoundException>(() => servis.PosudiKnjigu(999, knjiga.Id));
        Assert.Throws<KeyNotFoundException>(() => servis.PosudiKnjigu(k.Id, 999));
        Assert.Throws<ArgumentException>(() => servis.PosudiKnjigu(0, knjiga.Id));
        Assert.Equal(1, knjiga.DostupnoPrimjeraka);
    }

    [Fact]
    public void VracanjePovecavaDostupnost()
    {
        var (_, _, servis, k, knjiga) = Pripremi();
        var p = servis.PosudiKnjigu(k.Id, knjiga.Id);
        var kazna = servis.VratiKnjigu(p.Id);
        Assert.True(p.JeVracena);
        Assert.Equal(1, knjiga.DostupnoPrimjeraka);
        Assert.Equal(0m, kazna);
    }

    [Fact]
    public void DvostrukoVracanjeSeOdbija()
    {
        var (_, _, servis, k, knjiga) = Pripremi();
        var p = servis.PosudiKnjigu(k.Id, knjiga.Id);
        servis.VratiKnjigu(p.Id);
        Assert.Throws<InvalidOperationException>(() => servis.VratiKnjigu(p.Id));
        Assert.Equal(1, knjiga.DostupnoPrimjeraka);
    }

    [Fact]
    public void NepostojecaPosudbaSeNeMozeVratiti()
    {
        var (_, _, servis, _, _) = Pripremi();
        Assert.Throws<KeyNotFoundException>(() => servis.VratiKnjigu(999));
    }

    // DATA-DRIVEN: razliciti datumi i ocekivani iznosi kazne.
    [Theory]
    [InlineData(14, 0, "0")]
    [InlineData(15, 1, "0.50")]
    [InlineData(17, 3, "1.50")]
    [InlineData(20, 6, "3.00")]
    public void KaznaSeRacunaPoDanimaKasnjenja(int danVracanja, int kasnjenje, string iznos)
    {
        var (_, _, servis, _, _) = Pripremi();
        var datum = new DateTime(2026, 1, 1);
        var p = new Posudba { DatumPosudbe = datum };
        Assert.Equal(kasnjenje, servis.IzracunajDaneKasnjenja(p, datum.AddDays(danVracanja)));
        Assert.Equal(decimal.Parse(iznos, System.Globalization.CultureInfo.InvariantCulture),
            servis.IzracunajKaznu(p, datum.AddDays(danVracanja)));
    }

    [Fact]
    public void KaznaVraceneKnjigeNeRasteVremenom()
    {
        var (_, _, servis, _, _) = Pripremi();
        var p = new Posudba
        {
            DatumPosudbe = new DateTime(2026, 1, 1),
            DatumVracanja = new DateTime(2026, 1, 18)
        };
        Assert.Equal(1.50m, servis.IzracunajKaznu(p, new DateTime(2026, 8, 1)));
    }

    [Fact]
    public void AktivnePosudbeIHistorijaSeRazlikuju()
    {
        var (_, _, servis, k, knjiga) = Pripremi(2);
        var prva = servis.PosudiKnjigu(k.Id, knjiga.Id);
        servis.PosudiKnjigu(k.Id, knjiga.Id);
        servis.VratiKnjigu(prva.Id);
        Assert.Single(servis.AktivnePosudbe());
        Assert.Equal(2, servis.HistorijaPosudbi().Count);
    }
}
