# Fuentes de texturas 2K además de Poly Haven (2026-12-06)

Pedido del autor: «investiga por internet más texturas 2K además de las gratuitas de Poly Haven». Regla del proyecto: gratis y de uso comercial libre (CC0 de preferencia), origen y licencia anotados en `Juego/Assets/Terceros/LEEME.md`.

## Sirven (CC0, se pueden usar en el juego vendido, sin atribución obligatoria)
| Sitio | Licencia (leída en su página) | 2K | Telas y cueros | Nota |
|---|---|---|---|---|
| [ambientCG](https://ambientcg.com) | CC0 1.0 ([licencia](https://docs.ambientcg.com/license/)) | Sí: 1K, 2K, 4K, 8K en JPG y PNG (comprobado por su API) | Fabric 91, Leather 50, Carpet 16 | **La mejor después de Poly Haven.** Tiene API JSON (`https://ambientcg.com/api/v2/full_json?category=Fabric&include=downloadData`), así que se puede descargar por script igual que Poly Haven. |
| [TextureCan](https://www.texturecan.com) | CC0 1.0 ([términos](https://www.texturecan.com/terms/)) | Sin comprobar | Más de 650 texturas en total; la categoría Fabrics trae cueros («Black Woven Leather», «Brown Alligator Leather») | Descarga a mano. |
| [3DTextures.me](https://3dtextures.me/about/) | CC0 (página «about») | Sin comprobar (los packs 4K son pagos en Patreon y Ko-fi) | Etiqueta Fabric 207, Leather 32 (cuentan entradas, no solo texturas) | Descarga de a una. |

## Con cuidado
- [ShareTextures](https://www.sharetextures.com/p/license): dice CC0, pero su página de licencia habla de un «CC0 personalizado» con restricciones: vale solo si se baja de su sitio, y prohíbe bajar en automático. Usable a mano en el juego; nunca con script.

## No sirven o sin verificar
- [Textures.com](https://www.textures.com/terms-of-use): licencia propia, no CC0. La gratis es «Indie», con tope de 150.000 USD de ingresos o financiamiento, y prohíbe redistribuir las texturas. Descartada.
- [FreePBR](https://freepbr.com): gratis solo para uso no comercial; el comercial se compra (según reseñas, sin leer su página). Descartada.
- cgbookcase y Texturelabs: sus páginas de licencia dan 404 y no se pudo leer la licencia. Sin usar hasta verificarlas.

## Recomendación
Sumar **ambientCG** como segunda fuente fija, con el mismo script de descarga de 2K que Poly Haven (color, rugosidad y normal), sobre todo para telas y cueros, donde Poly Haven tiene poco. TextureCan y 3DTextures.me, a mano y solo para huecos puntuales. Cada descarga se anota en `Terceros/LEEME.md`.

**Aprobada 2026-12-07** («Sí, sumala»): script `herramientas/descargar_ambientcg.py` (`--lista Fabric` para ver ids y etiquetas; `Fabric036 ...` para bajar en 2K).
