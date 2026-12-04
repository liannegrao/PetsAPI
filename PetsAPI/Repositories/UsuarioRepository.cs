
using Microsoft.EntityFrameworkCore;
using PetsAPI.Data;
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public class UsuarioRepository : IUsuarioRepository
    {
        private readonly AppDbContext _context;

        public UsuarioRepository(AppDbContext context)
        {
            _context = context;
        }

        // Buscar todos os usuários
        public async Task<List<Usuario>> ObterTodosAsync()
        {
            return await _context.Usuarios
                .ToListAsync();
        }

        // Buscar usuário pelo ID
        public async Task<Usuario?> ObterPorIdAsync(int id)
        {
            return await _context.Usuarios
                .FindAsync(id);
        }

        // Buscar usuário pelo e-mail
        public async Task<Usuario?> ObterPorEmailAsync(string email)
        {
            return await _context.Usuarios
                .FirstOrDefaultAsync(u => u.Email == email);
        }

        // Verificar se o e-mail já existe
        public async Task<bool> EmailExisteAsync(string email)
        {
            return await _context.Usuarios
                .AnyAsync(u => u.Email == email);
        }

        // Cadastrar usuário
        public async Task<Usuario> AdicionarAsync(Usuario usuario)
        {
            _context.Usuarios.Add(usuario);

            await _context.SaveChangesAsync();

            return usuario;
        }

        // Atualizar usuário
        public async Task AtualizarAsync(Usuario usuario)
        {
            _context.Usuarios.Update(usuario);

            await _context.SaveChangesAsync();
        }

        // Desativar conta
        public async Task<bool> DesativarAsync(int id)
        {
            var usuario = await _context.Usuarios
                .FindAsync(id);

            if (usuario == null)
                return false;

            usuario.Ativo = false;

            await _context.SaveChangesAsync();

            return true;
        }
    }
}
