using Dapper;
using System.Data;
using UserService.Application.Abstractions.Persistence;
using UserService.Domain.Entities;
using UserService.Infrastructure.Persistence.Context;

namespace UserService.Infrastructure.Persistence.Repositories
{
    public class RefreshTokenRepository(DapperContext context) : IRefreshTokenRepository
    {
        private readonly DapperContext _context = context;

        public async Task<RefreshToken?> GetByTokenAsync(string token)
        {
            using var conn = _context.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<RefreshToken>(
                "SP_GetRefreshTokenByToken",
                new { Token = token },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<RefreshToken> CreateAsync(RefreshToken refreshToken)
        {
            if (refreshToken.Id == Guid.Empty)
                refreshToken.Id = Guid.NewGuid();

            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(
                "SP_CreateRefreshToken",
                new
                {
                    refreshToken.Id,
                    refreshToken.UserId,
                    refreshToken.Token,
                    refreshToken.ExpiresAt,
                    refreshToken.CreatedByIp,
                    refreshToken.Created,
                    refreshToken.Modified
                },
                commandType: CommandType.StoredProcedure);
            return refreshToken;
        }

        public async Task UpdateAsync(RefreshToken refreshToken)
        {
            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(
                "SP_UpdateRefreshToken",
                new
                {
                    refreshToken.Id,
                    refreshToken.RevokedAt,
                    refreshToken.ReplacedByToken,
                    refreshToken.Modified
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task RevokeAllForUserAsync(Guid userId)
        {
            using var conn = _context.CreateConnection();
            await conn.ExecuteAsync(
                "SP_RevokeAllRefreshTokensForUser",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);
        }
    }
}