using System;
using System.Text;
using PametnaBiblioteka.Data;
using PametnaBiblioteka.Menus;
using PametnaBiblioteka.Services;

Console.InputEncoding = Encoding.UTF8;
Console.OutputEncoding = Encoding.UTF8;

// Sva tri modula koriste iste podatke.
BibliotekaPodaci podaci = new BibliotekaPodaci();

KorisnikService korisnikService = new KorisnikService(podaci);
KnjigaService knjigaService = new KnjigaService(podaci);
RezervacijaService rezervacijaService = new RezervacijaService(podaci);

// Dinove rezervacije povezujemo s Edisovim preporukama
// i Emininim podsjetnicima preko njihovih interfejsa.
ProvjeraRezervacijaAdapter provjeraRezervacija = new ProvjeraRezervacijaAdapter(rezervacijaService);
PreporukaService preporukaService = new PreporukaService(podaci, provjeraRezervacija);
PodsjetnikService podsjetnikService = new PodsjetnikService(podaci, rezervacije: provjeraRezervacija);

// Posudba pri uspjehu evidentira rok u Emininom servisu.
// U PosudbaService.cs mora ostati i Dinova provjera rezervacija.
PosudbaService posudbaService = new PosudbaService(podaci, podsjetnikService);

PocetniPodaci.Ucitaj(korisnikService, knjigaService);

KorisniciMeni korisniciMeni = new KorisniciMeni(korisnikService);
KnjigeMeni knjigeMeni = new KnjigeMeni(knjigaService);
PosudbeMeni posudbeMeni = new PosudbeMeni(
    posudbaService, korisnikService, knjigaService);
PreporukeMeni preporukeMeni = new PreporukeMeni(
    preporukaService, korisnikService);
RezervacijeMeni rezervacijeMeni = new RezervacijeMeni(
    rezervacijaService, korisnikService, knjigaService);
PodsjetniciMeni podsjetniciMeni = new PodsjetniciMeni(podsjetnikService);

bool radi = true;
while (radi)
{
    // Prilikom prikaza glavnog menija provjeri ima li novih podsjetnika.
    podsjetnikService.ProvjeriIPosaljiPodsjetnike();

    Console.WriteLine("\n====================================");
    Console.WriteLine("       PAMETNA BIBLIOTEKA");
    Console.WriteLine("====================================");
    Console.WriteLine("\n        GLAVNI MENI");
    Console.WriteLine("\n1. Upravljanje korisnicima");
    Console.WriteLine("2. Inventar knjiga");
    Console.WriteLine("3. Sistem posudbe");
    Console.WriteLine("4. Preporuke knjiga (Edis)");
    Console.WriteLine("5. Rezervacije knjiga (Dino)");
    Console.WriteLine("6. Podsjetnici za vracanje (Emina)");
    Console.WriteLine("\n0. Izlaz iz aplikacije");
    Console.Write("\nIzaberite opciju: ");

    string opcija = Console.ReadLine()?.Trim() ?? "";
    switch (opcija)
    {
        case "1":
            korisniciMeni.Pokreni();
            break;
        case "2":
            knjigeMeni.Pokreni();
            break;
        case "3":
            posudbeMeni.Pokreni();
            break;
        case "4":
            preporukeMeni.Pokreni();
            break;
        case "5":
            rezervacijeMeni.Pokreni();
            break;
        case "6":
            podsjetniciMeni.Pokreni();
            break;
        case "0":
            radi = false;
            Console.WriteLine("\nHvala sto koristite PametnuBiblioteku!");
            break;
        default:
            Console.WriteLine("Nepostojeca opcija.");
            break;
    }
}

// Adapter ispunjava dva interfejsa koja su Edis i Emina nezavisno definisali.
internal sealed class ProvjeraRezervacijaAdapter : IProvjeraRezervacija, IStatusRezervacijaZaPodsjetnik
{
    private readonly RezervacijaService rezervacije;

    public ProvjeraRezervacijaAdapter(RezervacijaService rezervacije)
    {
        this.rezervacije = rezervacije ?? throw new ArgumentNullException(nameof(rezervacije));
    }

    public bool RezervisanaZaDrugog(int knjigaId, int korisnikId)
    {
        return rezervacije.RezervisanaZaDrugog(knjigaId, korisnikId);
    }
}
