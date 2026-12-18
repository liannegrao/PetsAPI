
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using PetsAPI.Data;
using PetsAPI.DTOs;
using PetsAPI.Models;
using PetsAPI.Repositories;

namespace PetsAPI.Services
{
    public class AuthService : IAuthService
    {
        public const string CodigoConviteDemonstracao = "THUNDERPETS-2026";

        private readonly IUsuarioRepository _repository;
        private readonly IPasswordHasher<Usuario> _hasher;
        private readonly IConfiguration _configuration;
        private readonly IHostEnvironment _ambiente;

        public AuthService(
            IUsuarioRepository repository,
            IPasswordHasher<Usuario> hasher,
            IConfiguration configuration,
            IHostEnvironment ambiente)
        {
            _repository = repository;
            _hasher = hasher;
            _configuration = configuration;
            _ambiente = ambiente;
        }

        // =====================================
        // CADASTRO DE USUÁRIO
        // =====================================

        public async Task<LoginRespostaDTO> CadastrarAsync(
            CadastroDTO dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            var perfil = dto.Perfil.Trim().ToLowerInvariant();

            if (!dto.Lgpd)
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Você deve concordar com os termos."
                };
            }

            if (dto.Nome.Trim().Length < 2)
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Informe um nome válido."
                };
            }

            if (perfil != "adotante" &&
                perfil != "doador" &&
                perfil != "mediador")
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Perfil inválido."
                };
            }

            if (perfil == "mediador" &&
                !ValidarConviteMediador(
                    email, dto.CodigoConvite))
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Convite de mediador inválido."
                };
            }

            if (await _repository.EmailExisteAsync(email))
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Este email já está cadastrado."
                };
            }

            var usuario = new Usuario
            {
                Nome = dto.Nome.Trim(),
                Email = email,
                Telefone = dto.Telefone,
                Perfil = perfil,
                Ativo = true,
                DataCadastro = DateTime.UtcNow
            };

            // Proteger a senha antes de salvar
            usuario.SenhaHash = _hasher.HashPassword(
                usuario, dto.Senha);

            try
            {
                await _repository.AdicionarAsync(usuario);
            }
            catch (DbUpdateException ex) when (
                ErrosBanco.EhDuplicidade(ex))
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Este email já está cadastrado."
                };
            }

            return new LoginRespostaDTO
            {
                Success = true,
                Usuario = ConverterUsuario(usuario)
            };
        }

        // =====================================
        // LOGIN
        // =====================================

        public async Task<LoginRespostaDTO> LoginAsync(
            LoginDTO dto)
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            var usuario =
                await _repository.ObterPorEmailAsync(email);

            if (usuario == null || !usuario.Ativo)
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Email ou senha incorretos."
                };
            }

            var resultado = _hasher.VerifyHashedPassword(
                usuario,
                usuario.SenhaHash,
                dto.Senha);

            if (resultado == PasswordVerificationResult.Failed)
            {
                return new LoginRespostaDTO
                {
                    Success = false,
                    Error = "Email ou senha incorretos."
                };
            }

            if (resultado ==
                PasswordVerificationResult.SuccessRehashNeeded)
            {
                usuario.SenhaHash = _hasher.HashPassword(
                    usuario, dto.Senha);

                await _repository.AtualizarAsync(usuario);
            }

            return GerarToken(usuario);
        }

        // =====================================
        // AUTORIZAÇÃO DO MEDIADOR
        // =====================================

        private bool ValidarConviteMediador(
            string email, string? codigo)
        {
            if (string.IsNullOrWhiteSpace(codigo))
            {
                return false;
            }

            if (_ambiente.IsDevelopment())
            {
                return CodigoConfere(codigo, CodigoConviteDemonstracao);
            }

            if (CodigoConfere(codigo, CodigoConviteDemonstracao))
            {
                return false;
            }

            var emailAutorizado =
                _configuration["Mediador:EmailAutorizado"];

            var codigoAutorizado =
                _configuration["Mediador:CodigoConvite"];

            if (string.IsNullOrWhiteSpace(emailAutorizado) ||
                string.IsNullOrWhiteSpace(codigoAutorizado))
            {
                return false;
            }

            if (!string.Equals(
                email,
                emailAutorizado.Trim(),
                StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            return CodigoConfere(codigo, codigoAutorizado);
        }

        private static bool CodigoConfere(string recebido, string autorizado)
        {
            var codigoRecebidoHash = SHA256.HashData(
                Encoding.UTF8.GetBytes(recebido));

            var codigoAutorizadoHash = SHA256.HashData(
                Encoding.UTF8.GetBytes(autorizado));

            return CryptographicOperations.FixedTimeEquals(
                codigoRecebidoHash,
                codigoAutorizadoHash);
        }

        // =====================================
        // GERAR TOKEN JWT
        // =====================================

        private LoginRespostaDTO GerarToken(Usuario usuario)
        {
            var chave = Convert.FromBase64String(
                _configuration["Jwt:Chave"]!);

            var credenciais = new SigningCredentials(
                new SymmetricSecurityKey(chave),
                SecurityAlgorithms.HmacSha256);

            var claims = new[]
            {
                new Claim(
                    JwtRegisteredClaimNames.Sub,
                    usuario.Id.ToString()),

                new Claim(
                    JwtRegisteredClaimNames.Jti,
                    Guid.NewGuid().ToString()),

                new Claim(
                    "role",
                    usuario.Perfil.ToLowerInvariant())
            };

            var minutos = _configuration.GetValue<int>(
                "Jwt:ExpiracaoMinutos", 60);

            var expiracao =
                DateTime.UtcNow.AddMinutes(minutos);

            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                notBefore: DateTime.UtcNow,
                expires: expiracao,
                signingCredentials: credenciais);

            return new LoginRespostaDTO
            {
                Success = true,
                Token = new JwtSecurityTokenHandler()
                    .WriteToken(token),

                Expiracao = expiracao,
                Usuario = ConverterUsuario(usuario)
            };
        }

        // =====================================
        // CONVERTER USUÁRIO PARA DTO
        // =====================================

        private static UsuarioDTO ConverterUsuario(
            Usuario usuario)
        {
            return new UsuarioDTO
            {
                Id = usuario.Id,
                Nome = usuario.Nome,
                Email = usuario.Email,
                Perfil = usuario.Perfil.ToLowerInvariant(),
                Telefone = usuario.Telefone,
                FotoUrl = usuario.FotoUrl,
                DataCadastro = usuario.DataCadastro,
                Ativo = usuario.Ativo
            };
        }
    }
}
