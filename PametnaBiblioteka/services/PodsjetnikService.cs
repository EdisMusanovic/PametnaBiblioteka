using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;

namespace PametnaBiblioteka.Services
{
    // Podsjetnici se spremaju u memoriju (in-app), bez stvarnog slanja emailova.
    // Prilikom svake provjere generisu se poruke za odgovarajuce datume.
    public class PodsjetnikService : IPodsjetnikRokaVracanja
    {
        private readonly BibliotekaPodaci podaci;
        private readonly Func<DateTime> danas;
        private readonly IStatusRezervacijaZaPodsjetnik? rezervacije;
        private readonly List<Podsjetnik> podsjetnici = new();
        private readonly Dictionary<int, DateTime> evidentiraniRokovi = new();
        private int sljedeciId = 1;

        public PodsjetnikService(
            BibliotekaPodaci podaci,
            Func<DateTime>? danas = null,
            IStatusRezervacijaZaPodsjetnik? rezervacije = null)
        {
            this.podaci = podaci ?? throw new ArgumentNullException(nameof(podaci));
            this.danas = danas ?? (() => DateTime.Today);
            this.rezervacije = rezervacije;
        }

        public int BrojEvidentiranihRokova => evidentiraniRokovi.Count;

        // Dino poziva ovu metodu nakon uspjesne posudbe.
        // Prilikom spajanja grana ostaje ista signatura interfejsa.
        public void EvidentirajRok(Posudba posudba)
        {
            if (posudba == null)
                throw new ArgumentNullException(nameof(posudba));
            if (posudba.Id <= 0)
                throw new ArgumentException("Posudba mora imati ispravan ID.", nameof(posudba));
            evidentiraniRokovi[posudba.Id] = posudba.RokVracanja.Date;
        }

        public IReadOnlyList<Podsjetnik> ProvjeriIPosaljiPodsjetnike()
        {
            DateTime datum = danas().Date;
            var novi = new List<Podsjetnik>();

            foreach (Posudba posudba in podaci.Posudbe.Where(p => !p.JeVracena))
            {
                int danaDoRoka = (posudba.RokVracanja.Date - datum).Days;
                VrstaPodsjetnika? vrsta = OdrediVrstu(danaDoRoka);
                if (vrsta == null)
                    continue;

                // Jedna obavijest za posudbu na jedan kalendarski dan.
                if (podsjetnici.Any(p => p.PosudbaId == posudba.Id && p.DatumSlanja.Date == datum))
                    continue;

                Korisnik? korisnik = podaci.Korisnici.FirstOrDefault(k => k.Id == posudba.KorisnikId);
                Knjiga? knjiga = podaci.Knjige.FirstOrDefault(k => k.Id == posudba.KnjigaId);
                if (korisnik == null || knjiga == null)
                    continue;

                string poruka = KreirajPoruku(knjiga.Naslov, posudba.RokVracanja.Date, danaDoRoka);
                if (rezervacije?.RezervisanaZaDrugog(posudba.KnjigaId, posudba.KorisnikId) == true)
                    poruka += " Knjiga je rezervisana za drugog korisnika.";

                Podsjetnik podsjetnik = new Podsjetnik
                {
                    Id = sljedeciId++,
                    PosudbaId = posudba.Id,
                    KorisnikId = korisnik.Id,
                    DatumSlanja = datum,
                    Vrsta = vrsta.Value,
                    Poruka = $"{korisnik.Ime}: {poruka}",
                    Procitan = false
                };
                podsjetnici.Add(podsjetnik);
                novi.Add(podsjetnik);
            }

            return novi;
        }

        public IReadOnlyList<Podsjetnik> SviPodsjetnici()
        {
            return podsjetnici.OrderByDescending(p => p.DatumSlanja)
                .ThenByDescending(p => p.Id).ToList();
        }

        public IReadOnlyList<Podsjetnik> PodsjetniciKorisnika(int korisnikId)
        {
            if (korisnikId <= 0)
                throw new ArgumentException("ID korisnika mora biti pozitivan.", nameof(korisnikId));
            if (!podaci.Korisnici.Any(k => k.Id == korisnikId))
                throw new KeyNotFoundException("Korisnik ne postoji.");
            return SviPodsjetnici().Where(p => p.KorisnikId == korisnikId).ToList();
        }

        public int BrojNeprocitanih(int korisnikId)
        {
            return PodsjetniciKorisnika(korisnikId).Count(p => !p.Procitan);
        }

        public void OznaciProcitanim(int podsjetnikId)
        {
            if (podsjetnikId <= 0)
                throw new ArgumentException("ID podsjetnika mora biti pozitivan.", nameof(podsjetnikId));
            Podsjetnik podsjetnik = podsjetnici.FirstOrDefault(p => p.Id == podsjetnikId)
                ?? throw new KeyNotFoundException("Podsjetnik ne postoji.");
            podsjetnik.Procitan = true;
        }

        private static VrstaPodsjetnika? OdrediVrstu(int danaDoRoka)
        {
            if (danaDoRoka == 3) return VrstaPodsjetnika.TriDanaPrije;
            if (danaDoRoka == 1) return VrstaPodsjetnika.DanPrije;
            if (danaDoRoka == 0) return VrstaPodsjetnika.DanIsteka;
            if (danaDoRoka < 0) return VrstaPodsjetnika.Kasnjenje;
            return null;
        }

        private static string KreirajPoruku(string naslov, DateTime rok, int danaDoRoka)
        {
            if (danaDoRoka == 3)
                return $"Knjigu '{naslov}' treba vratiti za 3 dana ({rok:dd.MM.yyyy.}).";
            if (danaDoRoka == 1)
                return $"Knjigu '{naslov}' treba vratiti sutra ({rok:dd.MM.yyyy.}).";
            if (danaDoRoka == 0)
                return $"Danas istice rok za knjigu '{naslov}' ({rok:dd.MM.yyyy.}).";
            return $"Rok za knjigu '{naslov}' istekao je prije {-danaDoRoka} dana ({rok:dd.MM.yyyy.}).";
        }
    }
}
