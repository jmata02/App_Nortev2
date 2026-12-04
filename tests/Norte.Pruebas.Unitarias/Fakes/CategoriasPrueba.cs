using Norte.Abstracciones.Modelo.Categorias;
using Norte.Abstracciones.Modelo.Comun;

namespace Norte.Pruebas.Unitarias.Fakes;

/// <summary>Categorías del catálogo para las pruebas: una de gasto y una de ingreso.</summary>
public static class CategoriasPrueba
{
    public static readonly Categoria Servicios =
        new() { Id = Guid.NewGuid(), Nombre = "Servicios", Tipo = TipoMovimiento.Gasto };

    public static readonly Categoria Salario =
        new() { Id = Guid.NewGuid(), Nombre = "Salario", Tipo = TipoMovimiento.Ingreso };

    public static CategoriaDAFake Catalogo() => new(Servicios, Salario);
}
