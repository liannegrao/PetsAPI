
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.RegularExpressions;
using PetsAPI.Repositories;
using PetsAPI.Services;

namespace PetsAPI.Controllers
{
    [Route("api/Pets")]
    [ApiController]
    public class PetImagensController : ControllerBase
    {
        private readonly IUsuarioRepository _usuarioRepository;
        private readonly IArmazenamentoImagem _armazenamento;
        private readonly IWebHostEnvironment _ambiente;

        private const long LimiteFoto = 5 * 1024 * 1024;

        public PetImagensController(
            IUsuarioRepository usuarioRepository,
            IArmazenamentoImagem armazenamento,
            IWebHostEnvironment ambiente)
        {
            _usuarioRepository = usuarioRepository;
            _armazenamento = armazenamento;
            _ambiente = ambiente;
        }

        // =====================================
        // UPLOAD DA FOTO DO ANIMAL
        // =====================================

        [Authorize(Roles = "doador,mediador")]
        [HttpPost("upload")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(6 * 1024 * 1024)]
        public async Task<IActionResult> Upload(
            IFormFile foto,
            CancellationToken cancellationToken)
        {
            if (!int.TryParse(
                User.FindFirst("sub")?.Value,
                out int usuarioId))
            {
                return Unauthorized();
            }

            var usuario =
                await _usuarioRepository.ObterPorIdAsync(
                    usuarioId);

            if (usuario == null ||
                !usuario.Ativo ||
                (usuario.Perfil != "doador" &&
                 usuario.Perfil != "mediador"))
            {
                return Forbid();
            }

            // Verificar se existe uma foto
            if (foto == null || foto.Length == 0)
            {
                return BadRequest(new
                {
                    mensagem = "Selecione uma imagem."
                });
            }

            // Limite de 5 MB
            if (foto.Length > LimiteFoto)
            {
                return BadRequest(new
                {
                    mensagem =
                        "A imagem deve ter no máximo 5 MB."
                });
            }

            // Ler o conteúdo da imagem
            using var memoria = new MemoryStream();

            await foto.CopyToAsync(
                memoria, cancellationToken);

            var bytes = memoria.ToArray();

            // Identificar o formato da imagem
            var extensao = IdentificarFormato(bytes);

            if (extensao == null)
            {
                return BadRequest(new
                {
                    mensagem =
                        "Envie uma imagem JPG, PNG ou WEBP."
                });
            }

            // Gerar nome exclusivo para a foto
            var nomeArquivo =
                Guid.NewGuid().ToString("N") + extensao;

            var contentType = extensao switch
            {
                ".jpg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            var urlLocal = Url.ActionLink(
                nameof(ObterImagem),
                values: new { nome = nomeArquivo });

            if (string.IsNullOrWhiteSpace(urlLocal))
            {
                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        mensagem =
                            "Não foi possível gerar o endereço da imagem."
                    });
            }

            string url;

            try
            {
                url = await _armazenamento.SalvarAsync(
                    bytes,
                    nomeArquivo,
                    contentType,
                    urlLocal,
                    cancellationToken);
            }
            catch (InvalidOperationException)
            {
                return StatusCode(
                    StatusCodes.Status503ServiceUnavailable,
                    new
                    {
                        mensagem =
                            "Não foi possível armazenar a imagem."
                    });
            }

            return Ok(new
            {
                success = true,
                mensagem = "Imagem enviada com sucesso.",
                url = url,
                foto_url = url
            });
        }

        // =====================================
        // CONSULTAR IMAGEM
        // =====================================

        [AllowAnonymous]
        [HttpGet("imagens/{nome}")]
        public IActionResult ObterImagem(string nome)
        {
            if (!Regex.IsMatch(
                nome,
                @"\A[a-f0-9]{32}\.(jpg|png|webp)\z"))
            {
                return NotFound();
            }

            var caminho = _armazenamento.CaminhoLocal(nome)
                ?? CaminhoPadrao();

            if (caminho == null)
            {
                return NotFound();
            }

            var contentType = Path.GetExtension(caminho).ToLowerInvariant() switch
            {
                ".jpg" or ".jpeg" => "image/jpeg",
                ".png" => "image/png",
                ".webp" => "image/webp",
                _ => "application/octet-stream"
            };

            Response.Headers["X-Content-Type-Options"] =
                "nosniff";

            return PhysicalFile(Path.GetFullPath(caminho), contentType);
        }

        private string? CaminhoPadrao()
        {
            if (string.IsNullOrWhiteSpace(_ambiente.WebRootPath))
            {
                return null;
            }

            var caminho = Path.Combine(
                _ambiente.WebRootPath, "img", "cao-gato.jpg");

            return System.IO.File.Exists(caminho) ? caminho : null;
        }

        // =====================================
        // VERIFICAR ASSINATURA DA IMAGEM
        // =====================================

        private static string? IdentificarFormato(
            byte[] bytes)
        {
            // JPG / JPEG
            if (bytes.Length >= 3 &&
                bytes[0] == 0xFF &&
                bytes[1] == 0xD8 &&
                bytes[2] == 0xFF)
            {
                return ".jpg";
            }

            // PNG
            byte[] png =
            {
                0x89, 0x50, 0x4E, 0x47,
                0x0D, 0x0A, 0x1A, 0x0A
            };

            if (bytes.Length >= 8 &&
                bytes.Take(8).SequenceEqual(png))
            {
                return ".png";
            }

            // WEBP
            if (bytes.Length >= 12 &&
                bytes[0] == 0x52 &&
                bytes[1] == 0x49 &&
                bytes[2] == 0x46 &&
                bytes[3] == 0x46 &&
                bytes[8] == 0x57 &&
                bytes[9] == 0x45 &&
                bytes[10] == 0x42 &&
                bytes[11] == 0x50)
            {
                return ".webp";
            }

            return null;
        }
    }
}
