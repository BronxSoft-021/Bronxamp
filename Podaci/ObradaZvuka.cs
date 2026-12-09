using Bronxamp.Zvuk;

namespace Bronxamp.Podaci;

public sealed record ObradaZvuka(OpseziZvuka Glavni, OpseziZvuka Preslusavanje, bool Limiter,
    bool Normalizuj, double CiljLufs, double PragDb)
{
    public static ObradaZvuka Iz(Podesavanja p) => new(
        new(p.EkvilajzerGlavnogIzlaza, p.BasGlavnogIzlaza, p.SrednjiGlavnogIzlaza, p.VisokiGlavnogIzlaza),
        new(p.EkvilajzerPreslusavanja, p.BasPreslusavanja, p.SrednjiPreslusavanja, p.VisokiPreslusavanja),
        p.Limiter, p.Normalizuj, p.CiljLufs, p.PragDb);

    public void Upisi(Podesavanja p)
    {
        (p.EkvilajzerGlavnogIzlaza, p.BasGlavnogIzlaza, p.SrednjiGlavnogIzlaza, p.VisokiGlavnogIzlaza) = Glavni;
        (p.EkvilajzerPreslusavanja, p.BasPreslusavanja, p.SrednjiPreslusavanja, p.VisokiPreslusavanja) = Preslusavanje;
        (p.Limiter, p.Normalizuj, p.CiljLufs, p.PragDb) = (Limiter, Normalizuj, CiljLufs, PragDb);
    }
}
