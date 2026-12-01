using System;

namespace PametnaBiblioteka.Models
{
    public enum VrstaPodsjetnika
    {
        TriDanaPrije,
        DanPrije,
        DanIsteka,
        Kasnjenje
    }

    public class Podsjetnik
    {
        public int Id { get; set; }
        public int PosudbaId { get; set; }
        public int KorisnikId { get; set; }
        public DateTime DatumSlanja { get; set; }
        public VrstaPodsjetnika Vrsta { get; set; }
        public string Poruka { get; set; } = string.Empty;
        public bool Procitan { get; set; }
    }
}
