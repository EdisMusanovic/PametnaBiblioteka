using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;

namespace PametnaBiblioteka.Services
{
    public class PosudbaService
    {
        private readonly BibliotekaPodaci podaci;
        private readonly IPodsjetnikRokaVracanja? podsjetnik;

        private const int RokDana = 14;
        private const decimal KaznaPoDanu = 0.50m;

        // Opcionalna veza za Eminin buduci modul podsjetnika.
        // Bez podsjetnika postojeci nacin rada ostaje nepromijenjen.
        public PosudbaService(
            BibliotekaPodaci podaci,
            IPodsjetnikRokaVracanja? podsjetnik = null)
        {
            this.podaci = podaci;
            this.podsjetnik = podsjetnik;
        }

        public Posudba PosudiKnjigu(int korisnikId, int knjigaId)
        {
            if (korisnikId <= 0 || knjigaId <= 0)
            {
                throw new ArgumentException(
                    "ID korisnika i knjige moraju biti pozitivni.");
            }

            Korisnik? korisnik = podaci.Korisnici
                .FirstOrDefault(k => k.Id == korisnikId);

            if (korisnik == null)
            {
                throw new KeyNotFoundException(
                    "Korisnik s unesenim ID-jem ne postoji.");
            }

            Knjiga? knjiga = podaci.Knjige
                .FirstOrDefault(k => k.Id == knjigaId);

            if (knjiga == null)
            {
                throw new KeyNotFoundException(
                    "Knjiga s unesenim ID-jem ne postoji.");
            }

            if (knjiga.DostupnoPrimjeraka <= 0)
            {
                throw new InvalidOperationException(
                    "Nema dostupnih primjeraka ove knjige.");
            }

            // Istekle rezervacije vise ne cuvaju primjerak.
            DateTime danas = DateTime.Today;
            foreach (Rezervacija r in podaci.Rezervacije)
            {
                if (r.Status == StatusRezervacije.Aktivna &&
                    r.DatumIsteka.Date < danas)
                {
                    r.Status = StatusRezervacije.Istekla;
                }
            }

            // Prednost imaju korisnici koji su rezervisali primjerak.
            Rezervacija? korisnikovaRezervacija = podaci.Rezervacije
                .Where(r => r.KnjigaId == knjigaId &&
                            r.KorisnikId == korisnikId &&
                            r.Status == StatusRezervacije.Aktivna)
                .OrderBy(r => r.Id)
                .FirstOrDefault();

            int rezervisanoZaDruge = podaci.Rezervacije.Count(r =>
                r.KnjigaId == knjigaId &&
                r.KorisnikId != korisnikId &&
                r.Status == StatusRezervacije.Aktivna);

            if (knjiga.DostupnoPrimjeraka <= rezervisanoZaDruge)
            {
                throw new InvalidOperationException(
                    "Preostali primjerci cuvaju se za druge rezervacije.");
            }

            Posudba posudba = new Posudba
            {
                Id = podaci.GenerisiPosudbaId(),
                KorisnikId = korisnikId,
                KnjigaId = knjigaId,
                DatumPosudbe = DateTime.Today,
                DatumVracanja = null
            };

            podaci.Posudbe.Add(posudba);

            knjiga.DostupnoPrimjeraka--;

            // Posudbom korisnik preuzima svoj rezervisani primjerak.
            if (korisnikovaRezervacija != null)
                korisnikovaRezervacija.Status = StatusRezervacije.Iskoristena;

            // Podsjetnik se evidentira samo ako je posudba uspjela.
            podsjetnik?.EvidentirajRok(posudba);

            return posudba;
        }


        public Posudba? NadjiPoId(int id)
        {
            return podaci.Posudbe
                .FirstOrDefault(p => p.Id == id);
        }


        public decimal VratiKnjigu(int posudbaId)
        {
            Posudba? posudba = NadjiPoId(posudbaId);

            if (posudba == null)
            {
                throw new KeyNotFoundException(
                    "Posudba s unesenim ID-jem ne postoji.");
            }

            if (posudba.JeVracena)
            {
                throw new InvalidOperationException(
                    "Ova knjiga je vec vracena.");
            }

            Knjiga? knjiga = podaci.Knjige
                .FirstOrDefault(k => k.Id == posudba.KnjigaId);

            if (knjiga == null)
            {
                throw new InvalidOperationException(
                    "Knjiga povezana s posudbom ne postoji.");
            }

            if (knjiga.DostupnoPrimjeraka >= knjiga.UkupnoPrimjeraka)
            {
                throw new InvalidOperationException(
                    "Nije moguce vratiti knjigu: " +
                    "stanje inventara nije ispravno.");
            }

            posudba.DatumVracanja = DateTime.Today;

            knjiga.DostupnoPrimjeraka++;

            return IzracunajKaznu(posudba);
        }

        public int IzracunajDaneKasnjenja(
            Posudba posudba,
            DateTime? datumProvjere = null)
        {

            DateTime datum = posudba.DatumVracanja
                ?? datumProvjere
                ?? DateTime.Today;

            DateTime rok = posudba.DatumPosudbe
                .AddDays(RokDana);

            int brojDana = (datum.Date - rok.Date).Days;

            return Math.Max(0, brojDana);
        }


        public decimal IzracunajKaznu(
            Posudba posudba,
            DateTime? datumProvjere = null)
        {
            int dani = IzracunajDaneKasnjenja(
                posudba, datumProvjere);

            return dani * KaznaPoDanu;
        }


        public IReadOnlyList<Posudba> AktivnePosudbe()
        {
            return podaci.Posudbe
                .Where(p => !p.JeVracena)
                .OrderBy(p => p.RokVracanja)
                .ThenBy(p => p.Id)
                .ToList();
        }


        public IReadOnlyList<Posudba> HistorijaPosudbi()
        {
            return podaci.Posudbe
                .OrderByDescending(p => p.DatumPosudbe)
                .ThenByDescending(p => p.Id)
                .ToList();
        }
    }
}
