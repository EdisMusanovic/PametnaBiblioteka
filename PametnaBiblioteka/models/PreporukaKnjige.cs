using System;

namespace PametnaBiblioteka.Models
{
    // Jedna preporucena knjiga s razlogom preporuke
    public class PreporukaKnjige
    {
        public Knjiga Knjiga { get; }
        public int BrojPosudbiZanra { get; }

        public PreporukaKnjige(Knjiga knjiga, int brojPosudbiZanra)
        {
            Knjiga = knjiga ?? throw new ArgumentNullException(nameof(knjiga));
            BrojPosudbiZanra = brojPosudbiZanra;
        }
    }
}
