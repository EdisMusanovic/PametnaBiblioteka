using System;
using System.Collections.Generic;
using PametnaBiblioteka.Services;
using Xunit;

namespace PametnaBiblioteka.Tests;

public class FakeRezervacijeTests
{
    // Zamjenski objekat simulira Dinov buduci sistem rezervacija.
    private sealed class LazneRezervacije : IStatusRezervacijaZaPodsjetnik
    {
        public int BrojProvjera { get; private set; }
        public bool RezervisanaZaDrugog(int knjigaId, int korisnikId)
        {
            BrojProvjera++;
            return knjigaId == 1 && korisnikId == 1;
        }
    }

    [Fact]
    public void FakeDodajeUpozorenjeZaRezervisanuKnjigu()
    {
        var podaci = new PametnaBiblioteka.Data.BibliotekaPodaci();
        podaci.Korisnici.Add(new PametnaBiblioteka.Models.Korisnik { Id = 1, Ime = "Emina" });
        podaci.Knjige.Add(new PametnaBiblioteka.Models.Knjiga { Id = 1, Naslov = "Knjiga" });
        podaci.Posudbe.Add(new PametnaBiblioteka.Models.Posudba
        {
            Id = 1, KorisnikId = 1, KnjigaId = 1,
            DatumPosudbe = new DateTime(2026, 11, 17)
        });
        var fake = new LazneRezervacije();
        var servis = new PodsjetnikService(podaci, () => new DateTime(2026, 12, 1), fake);
        var poruka = Assert.Single(servis.ProvjeriIPosaljiPodsjetnike());
        Assert.Contains("rezervisana za drugog korisnika", poruka.Poruka);
        Assert.Equal(1, fake.BrojProvjera);
    }

    [Fact]
    public void BezFakeObjektaPodsjetnikIRadi()
    {
        var podaci = new PametnaBiblioteka.Data.BibliotekaPodaci();
        podaci.Korisnici.Add(new PametnaBiblioteka.Models.Korisnik { Id = 1, Ime = "Emina" });
        podaci.Knjige.Add(new PametnaBiblioteka.Models.Knjiga { Id = 1, Naslov = "Knjiga" });
        podaci.Posudbe.Add(new PametnaBiblioteka.Models.Posudba
        {
            Id = 1, KorisnikId = 1, KnjigaId = 1,
            DatumPosudbe = new DateTime(2026, 11, 17)
        });
        var servis = new PodsjetnikService(podaci, () => new DateTime(2026, 12, 1));
        var poruka = Assert.Single(servis.ProvjeriIPosaljiPodsjetnike());
        Assert.DoesNotContain("rezervisana za drugog korisnika", poruka.Poruka);
    }
}
