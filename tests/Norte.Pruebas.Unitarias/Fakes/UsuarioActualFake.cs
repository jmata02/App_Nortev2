using Norte.Abstracciones.Servicios;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>Usuario "autenticado" fijo, en lugar del que sale del token JWT.</summary>
public class UsuarioActualFake : IUsuarioActual
{
    private readonly Guid _id;

    public UsuarioActualFake(Guid id)
    {
        _id = id;
    }

    public Guid ObtenerId() => _id;
}
