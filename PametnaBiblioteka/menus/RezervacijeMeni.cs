using System;
using System.Collections.Generic;
using PametnaBiblioteka.Helpers;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;

namespace PametnaBiblioteka.Menus
{
    // Konzolni meni za unaprijed rezervisane knjige.
    public class RezervacijeMeni
    {
        private readonly RezervacijaService rezervacije;
        private readonly KorisnikService korisnici;
        private readonly KnjigaService knjige;

        public RezervacijeMeni(
            RezervacijaService rezervacije,
            KorisnikService korisnici,
            KnjigaService knjige)
        {
            this.rezervacije = rezervacije;
            this.korisnici = korisnici;
            this.knjige = knjige;
        }

        public void Pokreni()
        {
            while (true)
            {
                Console.WriteLine("\n===== REZERVACIJE KNJIGA (DINO) =====");
                Console.WriteLine("1. Rezervisi knjigu");
                Console.WriteLine("2. Aktivne rezervacije");
                Console.WriteLine("3. Otkazi rezervaciju");
                Console.WriteLine("4. Historija rezervacija");
                Console.WriteLine("5. Provjeri slobodne primjerke");
                Console.WriteLine("0. Nazad na glavni meni");
                Console.Write("Izaberi opciju: ");

                string opcija = Console.ReadLine()?.Trim() ?? "";
                if (opcija == "0") return;

                Konzola.IzvrsiSigurno(() =>
                {
                    switch (opcija)
                    {
                        case "1": Rezervisi(); break;
                        case "2": Prikazi(rezervacije.AktivneRezervacije()); break;
                        case "3": Otkazi(); break;
                        case "4": Prikazi(rezervacije.SveRezervacije()); break;
                        case "5": Slobodno(); break;
                        default: Console.WriteLine("Nepostojeca opcija."); break;
                    }
                });
                Konzola.Pauza();
            }
        }

        private void Rezervisi()
        {
            Console.WriteLine("\n--- NOVA REZERVACIJA ---");
            int korisnikId = Konzola.UnesiPozitivanBroj("ID korisnika: ");
            int knjigaId = Konzola.UnesiPozitivanBroj("ID knjige: ");
            Rezervacija r = rezervacije.RezervisiKnjigu(korisnikId, knjigaId);
            Console.WriteLine($"Rezervacija uspjesna! ID: {r.Id}");
            Console.WriteLine($"Preuzeti najkasnije: {r.DatumIsteka:dd.MM.yyyy.}");
            Console.WriteLine("Za preuzimanje koristi Sistem posudbe (opcija 3).");
        }

        private void Otkazi()
        {
            int id = Konzola.UnesiPozitivanBroj("ID rezervacije: ");
            if (!Konzola.PotvrdiBrisanje())
            {
                Console.WriteLine("Otkazivanje nije potvrdjeno.");
                return;
            }
            rezervacije.OtkaziRezervaciju(id);
            Console.WriteLine("Rezervacija je otkazana.");
        }

        private void Slobodno()
        {
            int id = Konzola.UnesiPozitivanBroj("ID knjige: ");
            Console.WriteLine($"Slobodni primjerci za rezervisanje: {rezervacije.SlobodniPrimjerci(id)}");
        }

        private void Prikazi(IReadOnlyList<Rezervacija> lista)
        {
            if (lista.Count == 0)
            {
                Console.WriteLine("Nema rezervacija za prikaz.");
                return;
            }

            foreach (Rezervacija r in lista)
            {
                Korisnik? k = korisnici.NadjiPoId(r.KorisnikId);
                Knjiga? b = knjige.NadjiPoId(r.KnjigaId);
                Console.WriteLine("-----------------------------");
                Console.WriteLine($"ID rezervacije: {r.Id}");
                Console.WriteLine($"Korisnik: {k?.Ime} {k?.Prezime} (ID {r.KorisnikId})");
                Console.WriteLine($"Knjiga: {b?.Naslov} (ID {r.KnjigaId})");
                Console.WriteLine($"Kreirana: {r.DatumRezervacije:dd.MM.yyyy.}");
                Console.WriteLine($"Vazi do: {r.DatumIsteka:dd.MM.yyyy.}");
                Console.WriteLine($"Status: {r.Status}");
            }
            Console.WriteLine("-----------------------------");
        }
    }
}
