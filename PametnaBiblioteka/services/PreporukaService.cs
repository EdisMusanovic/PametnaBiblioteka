using System;
using System.Collections.Generic;
using System.Linq;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Models;

namespace PametnaBiblioteka.Services
{
    // Preporuke se racunaju iz postojece historije posudbi.
    public class PreporukaService
    {
        private readonly BibliotekaPodaci podaci;
        private readonly IProvjeraRezervacija? rezervacije;

        // Parametar rezervacije je opcionalan dok kolega ne napravi taj modul.
        public PreporukaService(
            BibliotekaPodaci podaci,
            IProvjeraRezervacija? rezervacije = null)
        {
            this.podaci = podaci ?? throw new ArgumentNullException(nameof(podaci));
            this.rezervacije = rezervacije;
        }

        public IReadOnlyList<PreporukaKnjige> PreporuciKnjige(
            int korisnikId, int maksimalno = 5)
        {
            if (korisnikId <= 0)
                throw new ArgumentException("ID korisnika mora biti pozitivan.");

            if (maksimalno <= 0)
                throw new ArgumentException("Broj preporuka mora biti pozitivan.");

            if (!podaci.Korisnici.Any(k => k.Id == korisnikId))
                throw new KeyNotFoundException("Korisnik ne postoji.");

            // Knjige koje je korisnik ranije posudio ne preporucujemo ponovo.
            HashSet<int> ranijePosudjene = podaci.Posudbe
                .Where(p => p.KorisnikId == korisnikId)
                .Select(p => p.KnjigaId)
                .ToHashSet();

            // Svaka posudba doprinosi popularnosti zanra kod tog korisnika.
            Dictionary<string, int> ucestalostZanrova = podaci.Posudbe
                .Where(p => p.KorisnikId == korisnikId)
                .Join(podaci.Knjige,
                    p => p.KnjigaId,
                    k => k.Id,
                    (p, k) => k.Zanr.Trim())
                .Where(zanr => !string.IsNullOrWhiteSpace(zanr))
                .GroupBy(zanr => zanr, StringComparer.OrdinalIgnoreCase)
                .ToDictionary(
                    grupa => grupa.Key,
                    grupa => grupa.Count(),
                    StringComparer.OrdinalIgnoreCase);

            // Bez historije posudbi nemamo osnov za personalizovanu preporuku.
            if (ucestalostZanrova.Count == 0)
                return new List<PreporukaKnjige>();

            return podaci.Knjige
                .Where(k => k.DostupnoPrimjeraka > 0)
                .Where(k => !ranijePosudjene.Contains(k.Id))
                .Where(k => ucestalostZanrova.ContainsKey(k.Zanr.Trim()))
                .Where(k => rezervacije == null ||
                    !rezervacije.RezervisanaZaDrugog(k.Id, korisnikId))
                .Select(k => new PreporukaKnjige(
                    k, ucestalostZanrova[k.Zanr.Trim()]))
                .OrderByDescending(p => p.BrojPosudbiZanra)
                .ThenBy(p => p.Knjiga.Naslov, StringComparer.OrdinalIgnoreCase)
                .ThenBy(p => p.Knjiga.Id)
                .Take(maksimalno)
                .ToList();
        }
    }
}
