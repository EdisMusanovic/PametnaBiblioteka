namespace PametnaBiblioteka.Services
{
    // Ugovor za Dinov buduci modul rezervacija.
    // U Emininim unit testovima koristi se fake implementacija.
    public interface IStatusRezervacijaZaPodsjetnik
    {
        bool RezervisanaZaDrugog(int knjigaId, int korisnikId);
    }
}
