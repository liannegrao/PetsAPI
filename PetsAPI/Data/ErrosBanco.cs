using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using Npgsql;

namespace PetsAPI.Data
{
    public static class ErrosBanco
    {
        public static bool EhDuplicidade(Exception ex)
        {
            for (Exception? erro = ex;
                 erro != null;
                 erro = erro.InnerException)
            {
                if (erro is MySqlException mysql &&
                    mysql.Number == 1062)
                {
                    return true;
                }

                if (erro is PostgresException postgres &&
                    postgres.SqlState ==
                    PostgresErrorCodes.UniqueViolation)
                {
                    return true;
                }
            }

            return false;
        }

        public static bool EhConflitoConcorrencia(Exception ex)
        {
            for (Exception? erro = ex;
                 erro != null;
                 erro = erro.InnerException)
            {
                if (erro is DbUpdateConcurrencyException)
                {
                    return true;
                }

                if (erro is MySqlException mysql &&
                    (mysql.Number == 1213 ||
                     mysql.Number == 1205))
                {
                    return true;
                }

                if (erro is PostgresException postgres &&
                    (postgres.SqlState ==
                        PostgresErrorCodes.DeadlockDetected ||
                     postgres.SqlState ==
                        PostgresErrorCodes.SerializationFailure ||
                     postgres.SqlState ==
                        PostgresErrorCodes.LockNotAvailable))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
