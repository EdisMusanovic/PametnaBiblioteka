using PametnaBiblioteka.Models;

namespace PametnaBiblioteka.Services
{
    // Ugovor za Eminin buduci modul podsjetnika o roku vracanja.
    // Dino koristi fake implementaciju samo u unit testovima.
    public interface IPodsjetnikRokaVracanja
    {
        void EvidentirajRok(Posudba posudba);
    }
}
