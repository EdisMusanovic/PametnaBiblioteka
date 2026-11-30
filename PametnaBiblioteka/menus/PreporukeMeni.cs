using System;
using PametnaBiblioteka.Helpers;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;

namespace PametnaBiblioteka.Menus
{
    // Konzolni prikaz Edisovog modula preporuka
    public class PreporukeMeni
    {
        private readonly PreporukaService preporuke;
        private readonly KorisnikService korisnici;

        public PreporukeMeni(
            PreporukaService preporuke,
            KorisnikService korisnici)
        {
            this.preporuke = preporuke;
            this.korisnici = korisnici;
        }

        public void Pokreni()
        {
            while (true)
            {
                Console.WriteLine("\n===== PREPORUKE KNJIGA =====");
                Console.WriteLine("1. Preporuci knjige korisniku");
                Console.WriteLine("0. Povratak na glavni meni");
                Console.Write("Izaberi opciju: ");

                string izbor = Console.ReadLine()?.Trim() ?? "";
                if (izbor == "0") return;

                if (izbor == "1")
                    Konzola.IzvrsiSigurno(PrikaziPreporuke);
                else
                    Console.WriteLine("Nepostojeca opcija.");

                Konzola.Pauza();
            }
        }

        private void PrikaziPreporuke()
        {
            int id = Konzola.UnesiPozitivanBroj("Unesi ID korisnika: ");
            Korisnik? korisnik = korisnici.NadjiPoId(id);
            if (korisnik == null)
                throw new System.Collections.Generic.KeyNotFoundException(
                    "Korisnik ne postoji.");

            var lista = preporuke.PreporuciKnjige(id);
            Console.WriteLine($"\nPreporuke za: {korisnik.Ime} {korisnik.Prezime}");

            if (lista.Count == 0)
            {
                Console.WriteLine(
                    "Trenutno nema personalizovanih preporuka. " +
                    "Korisnik treba posuditi knjigu ili nema drugih " +
                    "dostupnih knjiga iz citanih zanrova.");
                return;
            }

            foreach (PreporukaKnjige p in lista)
            {
                Console.WriteLine("---------------------------");
                Console.WriteLine($"ID: {p.Knjiga.Id}");
                Console.WriteLine($"Naslov: {p.Knjiga.Naslov}");
                Console.WriteLine($"Autor: {p.Knjiga.Autor}");
                Console.WriteLine($"Zanr: {p.Knjiga.Zanr}");
                Console.WriteLine($"Dostupno: {p.Knjiga.DostupnoPrimjeraka}");
                Console.WriteLine(
                    $"Razlog: Zanr je posudjivan {p.BrojPosudbiZanra} puta.");
            }
        }
    }
}
