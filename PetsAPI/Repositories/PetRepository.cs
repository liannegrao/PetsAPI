
using Microsoft.EntityFrameworkCore;
using PetsAPI.Data;
using PetsAPI.Models;

namespace PetsAPI.Repositories
{
    public class PetRepository : IPetRepository
    {
        private readonly AppDbContext _context;

        public PetRepository(AppDbContext context)
        {
            _context = context;
        }

        // =====================================
        // LISTAR TODOS OS ANIMAIS
        // =====================================

        public async Task<List<Pet>> ObterTodosAsync()
        {
            return await _context.Pets
                .AsNoTracking()
                .Include(p => p.Doador)
                .OrderByDescending(p => p.DataCadastro)
                .ToListAsync();
        }

        // =====================================
        // BUSCAR ANIMAL PELO ID
        // =====================================

        public async Task<Pet?> ObterPorIdAsync(int id)
        {
            return await _context.Pets
                .Include(p => p.Doador)
                .FirstOrDefaultAsync(p => p.Id == id);
        }

        // =====================================
        // LISTAR ANIMAIS DISPONÍVEIS
        // =====================================

        public async Task<List<Pet>>
            ObterDisponiveisAsync()
        {
            return await _context.Pets
                .AsNoTracking()
                .Include(p => p.Doador)
                .Where(p =>
                    !p.Adotado &&
                    (p.Status == PetDisponibilidade.Disponivel ||
                     p.Status == PetDisponibilidade.Aprovado))
                .OrderByDescending(p => p.DataCadastro)
                .ThenByDescending(p => p.Id)
                .ToListAsync();
        }

        // =====================================
        // FILTRAR POR ESPÉCIE
        // =====================================

        public async Task<List<Pet>>
            ObterPorEspecieAsync(string especie)
        {
            return await _context.Pets
                .AsNoTracking()
                .Include(p => p.Doador)
                .Where(p =>
                    p.Especie == especie &&
                    !p.Adotado &&
                    (p.Status == PetDisponibilidade.Disponivel ||
                     p.Status == PetDisponibilidade.Aprovado))
                .OrderByDescending(p => p.DataCadastro)
                .ThenByDescending(p => p.Id)
                .ToListAsync();
        }

        // =====================================
        // LISTAR ANIMAIS DO DOADOR
        // =====================================

        public async Task<List<Pet>>
            ObterPorDoadorAsync(int doadorId)
        {
            return await _context.Pets
                .AsNoTracking()
                .Include(p => p.Doador)
                .Where(p => p.DoadorId == doadorId)
                .OrderByDescending(p => p.DataCadastro)
                .ToListAsync();
        }

        // =====================================
        // RAÇA DO CATÁLOGO JÁ PUBLICADA
        // =====================================

        public async Task<Pet?> ObterPorCodigoCatalogoAsync(
            string codigo)
        {
            return await _context.Pets
                .Include(p => p.Doador)
                .Where(p => p.Cuidados == codigo)
                .OrderByDescending(p => p.Id)
                .FirstOrDefaultAsync();
        }

        public async Task<List<Pet>> ObterVinculosCatalogoAsync()
        {
            return await _context.Pets
                .AsNoTracking()
                .Where(p =>
                    p.Cuidados != null &&
                    p.Cuidados.StartsWith("tp-catalogo:"))
                .OrderByDescending(p => p.Id)
                .ToListAsync();
        }

        // =====================================
        // CADASTRAR ANIMAL
        // =====================================

        public async Task<Pet> AdicionarAsync(Pet pet)
        {
            await _context.Pets.AddAsync(pet);

            await _context.SaveChangesAsync();

            await _context.Entry(pet)
                .Reference(p => p.Doador)
                .LoadAsync();

            return pet;
        }

        // =====================================
        // ATUALIZAR ANIMAL
        // =====================================

        public async Task AtualizarAsync(Pet pet)
        {
            if (_context.Entry(pet).State ==
                EntityState.Detached)
            {
                throw new InvalidOperationException(
                    "Animal não está sendo monitorado.");
            }

            await _context.SaveChangesAsync();
        }

        // =====================================
        // EXCLUIR ANIMAL
        // =====================================

        public async Task<bool> ExcluirAsync(
            int id,
            bool removerSolicitacoes = false)
        {
            var pet = await _context.Pets.FindAsync(id);

            if (pet == null)
                return false;

            if (pet.Adotado || pet.Status == "adotado")
                return false;

            var solicitacoes = await _context.SolicitacoesAdocao
                .Where(s => s.PetId == id)
                .ToListAsync();

            if (solicitacoes.Count > 0 && !removerSolicitacoes)
                return false;

            await using var transacao =
                await _context.Database.BeginTransactionAsync();

            if (solicitacoes.Count > 0)
            {
                _context.SolicitacoesAdocao.RemoveRange(
                    solicitacoes);

                await _context.SaveChangesAsync();
            }

            _context.Pets.Remove(pet);

            await _context.SaveChangesAsync();

            await transacao.CommitAsync();

            return true;
        }
    }
}
