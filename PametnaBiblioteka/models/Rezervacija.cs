using System;

namespace PametnaBiblioteka.Models
{
    // Jedna rezervacija jednog primjerka odredjene knjige.
    public class Rezervacija
    {
        public int Id { get; set; }
        public int KorisnikId { get; set; }
        public int KnjigaId { get; set; }
        public DateTime DatumRezervacije { get; set; }
        public DateTime DatumIsteka { get; set; }
        public StatusRezervacije Status { get; set; } = StatusRezervacije.Aktivna;
    }
}
