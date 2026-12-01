using System.Collections.Generic;
using PametnaBiblioteka.Models;

namespace PametnaBiblioteka.Data
{
    // Zajednicke kolekcije za sve module.
    public class BibliotekaPodaci
    {
        public List<Korisnik> Korisnici { get; } = new();
        public List<Knjiga> Knjige { get; } = new();
        public List<Posudba> Posudbe { get; } = new();
        public List<Rezervacija> Rezervacije { get; } = new();

        private int sljedeciKorisnikId = 1;
        private int sljedeciKnjigaId = 1;
        private int sljedeciPosudbaId = 1;
        private int sljedeciRezervacijaId = 1;

        public int GenerisiKorisnikId() => sljedeciKorisnikId++;
        public int GenerisiKnjigaId() => sljedeciKnjigaId++;
        public int GenerisiPosudbaId() => sljedeciPosudbaId++;
        public int GenerisiRezervacijaId() => sljedeciRezervacijaId++;
    }
}
