namespace PametnaBiblioteka.Services
{
    // Ugovor za buduci sistem rezervacija (Dinov modul).
    // U testovima se moze zamijeniti laznim objektom (fake).
    public interface IProvjeraRezervacija
    {
        bool RezervisanaZaDrugog(int knjigaId, int korisnikId);
    }
}
