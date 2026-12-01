using System;
using PametnaBiblioteka.Helpers;
using PametnaBiblioteka.Models;
using PametnaBiblioteka.Services;

namespace PametnaBiblioteka.Menus
{
    public class PodsjetniciMeni
    {
        private readonly PodsjetnikService servis;

        public PodsjetniciMeni(PodsjetnikService servis)
        {
            this.servis = servis ?? throw new ArgumentNullException(nameof(servis));
        }

        public void Pokreni()
        {
            while (true)
            {
                Console.WriteLine("\n===== PODSJETNICI (EMINA) =====");
                Console.WriteLine("1. Provjeri i posalji podsjetnike");
                Console.WriteLine("2. Prikazi sve podsjetnike");
                Console.WriteLine("3. Podsjetnici jednog korisnika");
                Console.WriteLine("4. Oznaci podsjetnik procitanim");
                Console.WriteLine("0. Nazad");
                Console.Write("Izaberi opciju: ");
                string opcija = Console.ReadLine()?.Trim() ?? "";
                if (opcija == "0") return;

                Konzola.IzvrsiSigurno(() =>
                {
                    switch (opcija)
                    {
                        case "1":
                            var novi = servis.ProvjeriIPosaljiPodsjetnike();
                            Console.WriteLine($"Kreirano novih podsjetnika: {novi.Count}");
                            Prikazi(novi);
                            break;
                        case "2":
                            Prikazi(servis.SviPodsjetnici());
                            break;
                        case "3":
                            int korisnikId = Konzola.UnesiPozitivanBroj("ID korisnika: ");
                            Prikazi(servis.PodsjetniciKorisnika(korisnikId));
                            Console.WriteLine($"Neprocitanih: {servis.BrojNeprocitanih(korisnikId)}");
                            break;
                        case "4":
                            int id = Konzola.UnesiPozitivanBroj("ID podsjetnika: ");
                            servis.OznaciProcitanim(id);
                            Console.WriteLine("Podsjetnik je oznacen kao procitan.");
                            break;
                        default:
                            Console.WriteLine("Nepostojeca opcija.");
                            break;
                    }
                });
                Konzola.Pauza();
            }
        }

        private static void Prikazi(System.Collections.Generic.IReadOnlyList<Podsjetnik> lista)
        {
            if (lista.Count == 0)
            {
                Console.WriteLine("Nema podsjetnika za prikaz.");
                return;
            }
            foreach (Podsjetnik p in lista)
            {
                Console.WriteLine($"#{p.Id} | Posudba {p.PosudbaId} | {p.DatumSlanja:dd.MM.yyyy.}");
                Console.WriteLine($"{p.Poruka}");
                Console.WriteLine($"Status: {(p.Procitan ? "Procitan" : "Neprocitan")}");
            }
        }
    }
}
