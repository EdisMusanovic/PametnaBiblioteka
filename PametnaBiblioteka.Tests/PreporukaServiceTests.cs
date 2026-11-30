using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class PreporukaServiceTests
{
    private static (BibliotekaPodaci podaci, Korisnik korisnik, KnjigaService knjige)
        Pripremi()
    {
        var podaci = new BibliotekaPodaci();
        var korisnici = new KorisnikService(podaci);
        var knjige = new KnjigaService(podaci);
        var korisnik = korisnici.RegistrujKorisnika("Amar", "Hodzic", "amar@example.com");
        return (podaci, korisnik, knjige);
    }

    private static void DodajHistoriju(BibliotekaPodaci podaci, int korisnikId, int knjigaId)
    {
        podaci.Posudbe.Add(new Posudba
        {
            Id = podaci.GenerisiPosudbaId(),
            KorisnikId = korisnikId,
            KnjigaId = knjigaId,
            DatumPosudbe = DateTime.Today.AddDays(-5)
        });
    }

    [Fact]
    public void PreporucujeKnjiguIstogZanra()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Prva", "Autor A", "Roman", 2);
        var kandidat = knjige.DodajKnjigu("Druga", "Autor B", "Roman", 2);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);

        var rezultat = new PreporukaService(podaci).PreporuciKnjige(korisnik.Id);

        Assert.Single(rezultat);
        Assert.Equal(kandidat.Id, rezultat[0].Knjiga.Id);
        Assert.Equal(1, rezultat[0].BrojPosudbiZanra);
    }

    [Fact]
    public void BezHistorijeNemaPersonalizovanihPreporuka()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        knjige.DodajKnjigu("Knjiga", "Autor", "Roman", 1);

        Assert.Empty(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    [Fact]
    public void NepostojeciKorisnikPrijavljujeGresku()
    {
        var (podaci, _, _) = Pripremi();
        Assert.Throws<KeyNotFoundException>(() =>
            new PreporukaService(podaci).PreporuciKnjige(999));
    }

    // DATA-DRIVEN: jedan test se izvrsava za vise ulaznih podataka.
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void NeispravanKorisnikIdSeOdbija(int korisnikId)
    {
        var (podaci, _, _) = Pripremi();
        Assert.Throws<ArgumentException>(() =>
            new PreporukaService(podaci).PreporuciKnjige(korisnikId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void NeispravanBrojPreporukaSeOdbija(int maksimalno)
    {
        var (podaci, korisnik, _) = Pripremi();
        Assert.Throws<ArgumentException>(() =>
            new PreporukaService(podaci).PreporuciKnjige(korisnik.Id, maksimalno));
    }

    [Fact]
    public void RanijePosudjenaKnjigaSeNePreporucuje()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Pročitana", "Autor", "Roman", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        Assert.Empty(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    [Fact]
    public void NedostupnaKnjigaSeNePreporucuje()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Pročitana", "Autor", "Roman", 1);
        var nedostupna = knjige.DodajKnjigu("Nedostupna", "Autor", "Roman", 1);
        nedostupna.DostupnoPrimjeraka = 0;
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        Assert.Empty(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    [Fact]
    public void NePreporucujeDrugiZanr()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Pročitana", "Autor", "Roman", 1);
        knjige.DodajKnjigu("Nepovezana", "Autor", "Poezija", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        Assert.Empty(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    [Fact]
    public void MaksimalanBrojOgranicavaRezultat()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Pročitana", "Autor", "Roman", 1);
        knjige.DodajKnjigu("Kandidat A", "Autor", "Roman", 1);
        knjige.DodajKnjigu("Kandidat B", "Autor", "Roman", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        Assert.Single(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id, 1));
    }

    [Fact]
    public void PopularnijiZanrImaPrednost()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var roman = knjige.DodajKnjigu("Roman A", "Autor", "Roman", 2);
        var pjesma = knjige.DodajKnjigu("Poezija A", "Autor", "Poezija", 1);
        var najbolji = knjige.DodajKnjigu("Roman B", "Autor", "Roman", 1);
        var drugi = knjige.DodajKnjigu("Poezija B", "Autor", "Poezija", 1);
        DodajHistoriju(podaci, korisnik.Id, roman.Id);
        DodajHistoriju(podaci, korisnik.Id, roman.Id);
        DodajHistoriju(podaci, korisnik.Id, pjesma.Id);

        var rezultat = new PreporukaService(podaci).PreporuciKnjige(korisnik.Id);
        Assert.Equal(new[] { najbolji.Id, drugi.Id }, rezultat.Select(x => x.Knjiga.Id));
        Assert.Equal(2, rezultat[0].BrojPosudbiZanra);
    }

    [Fact]
    public void IstiRezultatSeSortiraPoNaslovu()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Započeta", "Autor", "Roman", 1);
        knjige.DodajKnjigu("Zadnja", "Autor", "Roman", 1);
        knjige.DodajKnjigu("Abeceda", "Autor", "Roman", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);

        var rezultat = new PreporukaService(podaci).PreporuciKnjige(korisnik.Id);
        Assert.Equal(new[] { "Abeceda", "Zadnja" }, rezultat.Select(x => x.Knjiga.Naslov));
    }

    [Fact]
    public void ZanrSePorediBezVelikihIMalihSlova()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Prva", "Autor", "ROMAN", 1);
        knjige.DodajKnjigu("Druga", "Autor", "roman", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        Assert.Single(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    [Fact]
    public void DrugiKorisnikNeUticeNaMojePreporuke()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var drugiKorisnik = new KorisnikService(podaci)
            .RegistrujKorisnika("Lejla", "Kovac", "lejla@example.com");
        var roman = knjige.DodajKnjigu("Roman", "Autor", "Roman", 2);
        knjige.DodajKnjigu("Drugi roman", "Autor", "Roman", 2);
        DodajHistoriju(podaci, drugiKorisnik.Id, roman.Id);

        Assert.Empty(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    // ZAMJENSKI OBJEKAT: simulira Dinov modul rezervacija.
    private sealed class LaznaProvjeraRezervacija : IProvjeraRezervacija
    {
        private readonly int blokiranaKnjigaId;
        public int BrojPoziva { get; private set; }

        public LaznaProvjeraRezervacija(int blokiranaKnjigaId)
        {
            this.blokiranaKnjigaId = blokiranaKnjigaId;
        }

        public bool RezervisanaZaDrugog(int knjigaId, int korisnikId)
        {
            BrojPoziva++;
            return knjigaId == blokiranaKnjigaId;
        }
    }

    [Fact]
    public void ZamjenskiObjekatBlokiraRezervisanuKnjigu()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Pročitana", "Autor", "Roman", 1);
        var blokirana = knjige.DodajKnjigu("Rezervisana", "Autor", "Roman", 1);
        var slobodna = knjige.DodajKnjigu("Slobodna", "Autor", "Roman", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        var fake = new LaznaProvjeraRezervacija(blokirana.Id);

        var rezultat = new PreporukaService(podaci, fake).PreporuciKnjige(korisnik.Id);

        Assert.Single(rezultat);
        Assert.Equal(slobodna.Id, rezultat[0].Knjiga.Id);
        Assert.Equal(2, fake.BrojPoziva);
    }

    [Fact]
    public void BezZamjenskogObjektaKnjigaMozeBitiPreporucena()
    {
        var (podaci, korisnik, knjige) = Pripremi();
        var procitana = knjige.DodajKnjigu("Pročitana", "Autor", "Roman", 1);
        knjige.DodajKnjigu("Slobodna", "Autor", "Roman", 1);
        DodajHistoriju(podaci, korisnik.Id, procitana.Id);
        Assert.Single(new PreporukaService(podaci).PreporuciKnjige(korisnik.Id));
    }

    [Fact]
    public void KonstruktorOdbijaNullPodatke()
    {
        Assert.Throws<ArgumentNullException>(() => new PreporukaService(null!));
    }

    [Fact]
    public void ModelPreporukeOdbijaNullKnjigu()
    {
        Assert.Throws<ArgumentNullException>(() => new PreporukaKnjige(null!, 1));
    }
}
