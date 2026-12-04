
using Microsoft.EntityFrameworkCore;
using PetsAPI.Data;
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public class DepoimentoRepository : IDepoimentoRepository
    {
        private readonly AppDbContext _context;

        public DepoimentoRepository(AppDbContext context)
        {
            _context = context;
        }

        // Buscar todos os depoimentos
        public async Task<List<Depoimento>> ObterTodosAsync()
        {
            return await _context.Depoimentos
                .Include(d => d.Usuario)
                .Include(d => d.Mediador)
                .OrderByDescending(d => d.DataCadastro)
                .ToListAsync();
        }

        // Buscar depoimento pelo ID
        public async Task<Depoimento?> ObterPorIdAsync(int id)
        {
            return await _context.Depoimentos
                .Include(d => d.Usuario)
                .Include(d => d.Mediador)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        // Buscar depoimentos aprovados
        public async Task<List<Depoimento>> ObterAprovadosAsync()
        {
            return await _context.Depoimentos
                .Include(d => d.Usuario)
                .Where(d => d.Status == "aprovado")
                .OrderByDescending(d => d.DataCadastro)
                .ToListAsync();
        }

        // Buscar depoimentos pendentes
        public async Task<List<Depoimento>> ObterPendentesAsync()
        {
            return await _context.Depoimentos
                .Include(d => d.Usuario)
                .Where(d => d.Status == "pendente")
                .OrderBy(d => d.DataCadastro)
                .ToListAsync();
        }

        // Buscar depoimentos de um usuário
        public async Task<List<Depoimento>>
            ObterPorUsuarioAsync(int usuarioId)
        {
            return await _context.Depoimentos
                .Where(d => d.UsuarioId == usuarioId)
                .OrderByDescending(d => d.DataCadastro)
                .ToListAsync();
        }

        // POST - Cadastrar depoimento
        public async Task<Depoimento> AdicionarAsync(
            Depoimento depoimento)
        {
            _context.Depoimentos.Add(depoimento);

            await _context.SaveChangesAsync();

            return depoimento;
        }

        // PUT - Atualizar depoimento
        public async Task AtualizarAsync(Depoimento depoimento)
        {
            _context.Depoimentos.Update(depoimento);

            await _context.SaveChangesAsync();
        }

        // DELETE - Excluir depoimento
        public async Task<bool> ExcluirAsync(int id)
        {
            var depoimento = await _context.Depoimentos
                .FindAsync(id);

            if (depoimento == null)
                return false;

            _context.Depoimentos.Remove(depoimento);

            await _context.SaveChangesAsync();

            return true;
        }
    }
}
