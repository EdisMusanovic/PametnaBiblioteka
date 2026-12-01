using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;

namespace PametnaBiblioteka.Services
{
    // Rezervacije su rezervisani primjerci za preuzimanje u roku od 7 dana.
    // Rezervacija ne mijenja fizicki broj primjeraka; mijenja broj slobodnih.
    public class RezervacijaService
    {
        public const int RokZaPreuzimanjeDana = 7;

        private readonly BibliotekaPodaci podaci;
        private readonly Func<DateTime> danas;

        public RezervacijaService(
            BibliotekaPodaci podaci,
            Func<DateTime>? danas = null)
        {
            this.podaci = podaci ?? throw new ArgumentNullException(nameof(podaci));
            this.danas = danas ?? (() => DateTime.Today);
        }

        private DateTime Danas => danas().Date;

        // Rezervacija koja je prosla rok automatski oslobadja primjerak.
        public void OsvjeziIstekle()
        {
            foreach (Rezervacija r in podaci.Rezervacije)
            {
                if (r.Status == StatusRezervacije.Aktivna &&
                    r.DatumIsteka.Date < Danas)
                {
                    r.Status = StatusRezervacije.Istekla;
                }
            }
        }

        public Rezervacija RezervisiKnjigu(int korisnikId, int knjigaId)
        {
            OsvjeziIstekle();

            if (korisnikId <= 0 || knjigaId <= 0)
                throw new ArgumentException("ID korisnika i knjige moraju biti pozitivni.");

            if (!podaci.Korisnici.Any(k => k.Id == korisnikId))
                throw new KeyNotFoundException("Korisnik s datim ID-jem ne postoji.");

            Knjiga knjiga = podaci.Knjige.FirstOrDefault(k => k.Id == knjigaId)
                ?? throw new KeyNotFoundException("Knjiga s datim ID-jem ne postoji.");

            bool vecRezervisao = podaci.Rezervacije.Any(r =>
                r.KorisnikId == korisnikId &&
                r.KnjigaId == knjigaId &&
                r.Status == StatusRezervacije.Aktivna);

            if (vecRezervisao)
                throw new InvalidOperationException("Korisnik vec ima aktivnu rezervaciju ove knjige.");

            if (SlobodniPrimjerci(knjigaId) <= 0)
                throw new InvalidOperationException("Nema slobodnih primjeraka za novu rezervaciju.");

            Rezervacija rezervacija = new Rezervacija
            {
                Id = podaci.GenerisiRezervacijaId(),
                KorisnikId = korisnikId,
                KnjigaId = knjigaId,
                DatumRezervacije = Danas,
                DatumIsteka = Danas.AddDays(RokZaPreuzimanjeDana),
                Status = StatusRezervacije.Aktivna
            };

            podaci.Rezervacije.Add(rezervacija);
            return rezervacija;
        }

        // Broj primjeraka koji nisu ni posudjeni ni rezervisani.
        public int SlobodniPrimjerci(int knjigaId)
        {
            OsvjeziIstekle();

            Knjiga knjiga = podaci.Knjige.FirstOrDefault(k => k.Id == knjigaId)
                ?? throw new KeyNotFoundException("Knjiga s datim ID-jem ne postoji.");

            int aktivneRezervacije = podaci.Rezervacije.Count(r =>
                r.KnjigaId == knjigaId &&
                r.Status == StatusRezervacije.Aktivna);

            return Math.Max(0, knjiga.DostupnoPrimjeraka - aktivneRezervacije);
        }

        public void OtkaziRezervaciju(int rezervacijaId)
        {
            OsvjeziIstekle();

            Rezervacija rezervacija = podaci.Rezervacije
                .FirstOrDefault(r => r.Id == rezervacijaId)
                ?? throw new KeyNotFoundException("Rezervacija s datim ID-jem ne postoji.");

            if (rezervacija.Status != StatusRezervacije.Aktivna)
                throw new InvalidOperationException("Otkazati se moze samo aktivna rezervacija.");

            rezervacija.Status = StatusRezervacije.Otkazana;
        }

        public IReadOnlyList<Rezervacija> AktivneRezervacije()
        {
            OsvjeziIstekle();
            return podaci.Rezervacije
                .Where(r => r.Status == StatusRezervacije.Aktivna)
                .OrderBy(r => r.DatumIsteka)
                .ThenBy(r => r.Id)
                .ToList();
        }

        public IReadOnlyList<Rezervacija> SveRezervacije()
        {
            OsvjeziIstekle();
            return podaci.Rezervacije.OrderBy(r => r.Id).ToList();
        }

        // Ugovor za naknadno povezivanje s Edisovim preporukama.
        public bool RezervisanaZaDrugog(int knjigaId, int korisnikId)
        {
            OsvjeziIstekle();
            Knjiga? knjiga = podaci.Knjige.FirstOrDefault(k => k.Id == knjigaId);
            if (knjiga == null) return false;

            int tudje = podaci.Rezervacije.Count(r =>
                r.KnjigaId == knjigaId &&
                r.KorisnikId != korisnikId &&
                r.Status == StatusRezervacije.Aktivna);

            return knjiga.DostupnoPrimjeraka <= tudje;
        }
    }
}
