using System.Collections.Generic;
using System.Threading.Tasks;
using Dapper;
using SLib23T1080001.DataLayer.Interfaces;
using SLib23T1080001.Models.DTOs;
using SLib23T1080001.Models.Entities;

namespace SLib23T1080001.DataLayer.SQLServer
{
    public class BookRepository : IBookRepository
    {
        private readonly DbHelper _dbHelper;

        public BookRepository(DbHelper dbHelper)
        {
            _dbHelper = dbHelper;
        }

        public async Task<(IEnumerable<BookDTO> Data, int TotalCount)> SearchAsync(
            string? searchTerm = null,
            int? categoryId = null,
            int? publisherId = null,
            int? languageId = null,
            int page = 1,
            int pageSize = 10)
        {
            using var connection = _dbHelper.GetConnection();

            if (page < 1) page = 1;
            if (pageSize < 1) pageSize = 10;
            int offset = (page - 1) * pageSize;

            var parameters = new DynamicParameters();
            var whereClauses = new List<string> { "1 = 1" };

            if (categoryId.HasValue && categoryId.Value > 0)
            {
                // whereClauses.Add(@"EXISTS (
                //     SELECT 1 FROM dbo.BookCategories bc
                //     WHERE bc.BookId = b.BookId AND bc.CategoryId = @CategoryId
                // )");
                whereClauses.Add(@"EXISTS (
                    SELECT 1 FROM BookCategories bc
                    WHERE bc.BookId = b.BookId AND bc.CategoryId = @CategoryId
                )");
                parameters.Add("CategoryId", categoryId.Value);
            }

            if (publisherId.HasValue && publisherId.Value > 0)
            {
                whereClauses.Add("b.PublisherId = @PublisherId");
                parameters.Add("PublisherId", publisherId.Value);
            }

            if (languageId.HasValue && languageId.Value > 0)
            {
                whereClauses.Add("b.LanguageId = @LanguageId");
                parameters.Add("LanguageId", languageId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                // whereClauses.Add(@"(
                //     b.Title LIKE @SearchTerm
                //     OR b.Subtitle LIKE @SearchTerm
                //     OR EXISTS (
                //         SELECT 1 FROM dbo.BookAuthors ba
                //         INNER JOIN dbo.Authors a ON ba.AuthorId = a.AuthorId
                //         WHERE ba.BookId = b.BookId AND a.AuthorName LIKE @SearchTerm
                //     )
                // )");
                whereClauses.Add(@"(
                    b.Title LIKE @SearchTerm
                    OR b.Subtitle LIKE @SearchTerm
                    OR EXISTS (
                        SELECT 1 FROM BookAuthors ba
                        INNER JOIN Authors a ON ba.AuthorId = a.AuthorId
                        WHERE ba.BookId = b.BookId AND a.AuthorName LIKE @SearchTerm
                    )
                )");
                parameters.Add("SearchTerm", $"%{searchTerm.Trim()}%");
            }

            string whereSql = string.Join(" AND ", whereClauses);

            // string countSql = $@"
            //     SELECT COUNT(*)
            //     FROM dbo.Books b
            //     WHERE {whereSql};";
            string countSql = $@"
                SELECT COUNT(*)
                FROM Books b
                WHERE {whereSql};";

            // string dataSql = $@"
            //     SELECT
            //         b.*,
            //         p.PublisherName,
            //         l.LanguageName,
            //         (
            //             SELECT STRING_AGG(a.AuthorName, N', ') WITHIN GROUP (ORDER BY ba.AuthorOrder)
            //             FROM dbo.BookAuthors ba
            //             INNER JOIN dbo.Authors a ON ba.AuthorId = a.AuthorId
            //             WHERE ba.BookId = b.BookId
            //         ) AS AuthorNames,
            //         (
            //             SELECT STRING_AGG(c.CategoryName, N', ') WITHIN GROUP (ORDER BY c.CategoryName)
            //             FROM dbo.BookCategories bc
            //             INNER JOIN dbo.Categories c ON bc.CategoryId = c.CategoryId
            //             WHERE bc.BookId = b.BookId
            //         ) AS CategoryNames,
            //         (
            //             SELECT COUNT(*)
            //             FROM dbo.BookCopies cp
            //             WHERE cp.BookId = b.BookId
            //         ) AS CopyCount
            //     FROM dbo.Books b
            //     LEFT JOIN dbo.Publishers p ON b.PublisherId = p.PublisherId
            //     LEFT JOIN dbo.Languages l ON b.LanguageId = l.LanguageId
            //     WHERE {whereSql}
            //     ORDER BY b.BookId DESC
            //     OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";
            string dataSql = $@"
                SELECT
                    b.*,
                    p.PublisherName,
                    l.LanguageName,
                    (
                        SELECT GROUP_CONCAT(a.AuthorName ORDER BY ba.AuthorOrder SEPARATOR ', ')
                        FROM BookAuthors ba
                        INNER JOIN Authors a ON ba.AuthorId = a.AuthorId
                        WHERE ba.BookId = b.BookId
                    ) AS AuthorNames,
                    (
                        SELECT GROUP_CONCAT(c.CategoryName ORDER BY c.CategoryName SEPARATOR ', ')
                        FROM BookCategories bc
                        INNER JOIN Categories c ON bc.CategoryId = c.CategoryId
                        WHERE bc.BookId = b.BookId
                    ) AS CategoryNames,
                    (
                        SELECT COUNT(*)
                        FROM BookCopies cp
                        WHERE cp.BookId = b.BookId
                    ) AS CopyCount
                FROM Books b
                LEFT JOIN Publishers p ON b.PublisherId = p.PublisherId
                LEFT JOIN Languages l ON b.LanguageId = l.LanguageId
                WHERE {whereSql}
                ORDER BY b.BookId DESC
                LIMIT @PageSize OFFSET @Offset;";

            parameters.Add("Offset", offset);
            parameters.Add("PageSize", pageSize);

            int totalCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);
            var data = await connection.QueryAsync<BookDTO>(dataSql, parameters);

            return (data, totalCount);
        }

        public async Task<BookDTO?> GetAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     SELECT
            //         b.*,
            //         p.PublisherName,
            //         l.LanguageName,
            //         (
            //             SELECT STRING_AGG(a.AuthorName, N', ') WITHIN GROUP (ORDER BY ba.AuthorOrder)
            //             FROM dbo.BookAuthors ba
            //             INNER JOIN dbo.Authors a ON ba.AuthorId = a.AuthorId
            //             WHERE ba.BookId = b.BookId
            //         ) AS AuthorNames,
            //         (
            //             SELECT STRING_AGG(c.CategoryName, N', ') WITHIN GROUP (ORDER BY c.CategoryName)
            //             FROM dbo.BookCategories bc
            //             INNER JOIN dbo.Categories c ON bc.CategoryId = c.CategoryId
            //             WHERE bc.BookId = b.BookId
            //         ) AS CategoryNames,
            //         (
            //             SELECT COUNT(*)
            //             FROM dbo.BookCopies cp
            //             WHERE cp.BookId = b.BookId
            //         ) AS CopyCount
            //     FROM dbo.Books b
            //     LEFT JOIN dbo.Publishers p ON b.PublisherId = p.PublisherId
            //     LEFT JOIN dbo.Languages l ON b.LanguageId = l.LanguageId
            //     WHERE b.BookId = @Id;";
            string sql = @"
                SELECT
                    b.*,
                    p.PublisherName,
                    l.LanguageName,
                    (
                        SELECT GROUP_CONCAT(a.AuthorName ORDER BY ba.AuthorOrder SEPARATOR ', ')
                        FROM BookAuthors ba
                        INNER JOIN Authors a ON ba.AuthorId = a.AuthorId
                        WHERE ba.BookId = b.BookId
                    ) AS AuthorNames,
                    (
                        SELECT GROUP_CONCAT(c.CategoryName ORDER BY c.CategoryName SEPARATOR ', ')
                        FROM BookCategories bc
                        INNER JOIN Categories c ON bc.CategoryId = c.CategoryId
                        WHERE bc.BookId = b.BookId
                    ) AS CategoryNames,
                    (
                        SELECT COUNT(*)
                        FROM BookCopies cp
                        WHERE cp.BookId = b.BookId
                    ) AS CopyCount
                FROM Books b
                LEFT JOIN Publishers p ON b.PublisherId = p.PublisherId
                LEFT JOIN Languages l ON b.LanguageId = l.LanguageId
                WHERE b.BookId = @Id;";
            return await connection.QueryFirstOrDefaultAsync<BookDTO>(sql, new { Id = id });
        }

        public async Task<int> AddAsync(Book entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     INSERT INTO dbo.Books (
            //         Title, PublisherId, LanguageId, PublicationYear, PageCount, IsActive, CreatedAt
            //     )
            //     VALUES (
            //         @Title, @PublisherId, @LanguageId, @PublicationYear, @PageCount, @IsActive, SYSDATETIME()
            //     );
            //     SELECT CAST(SCOPE_IDENTITY() AS INT);";
            string sql = @"
                INSERT INTO Books (
                    Title, PublisherId, LanguageId, PublicationYear, PageCount, IsActive, CreatedAt
                )
                VALUES (
                    @Title, @PublisherId, @LanguageId, @PublicationYear, @PageCount, @IsActive, NOW()
                );
                SELECT LAST_INSERT_ID();";
            return await connection.ExecuteScalarAsync<int>(sql, entity);
        }

        public async Task<bool> UpdateAsync(Book entity)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Books
            //     SET ISBN = @ISBN,
            //         Title = @Title,
            //         Subtitle = @Subtitle,
            //         PublisherId = @PublisherId,
            //         LanguageId = @LanguageId,
            //         PublicationYear = @PublicationYear,
            //         Edition = @Edition,
            //         Description = @Description,
            //         PageCount = @PageCount,
            //         CoverImagePath = @CoverImagePath,
            //         IsActive = @IsActive,
            //         UpdatedAt = SYSDATETIME()
            //     WHERE BookId = @BookId;";
            string sql = @"
                UPDATE Books
                SET ISBN = @ISBN,
                    Title = @Title,
                    Subtitle = @Subtitle,
                    PublisherId = @PublisherId,
                    LanguageId = @LanguageId,
                    PublicationYear = @PublicationYear,
                    Edition = @Edition,
                    Description = @Description,
                    PageCount = @PageCount,
                    CoverImagePath = @CoverImagePath,
                    IsActive = @IsActive,
                    UpdatedAt = NOW()
                WHERE BookId = @BookId;";
            int rowsAffected = await connection.ExecuteAsync(sql, entity);
            return rowsAffected > 0;
        }

        public async Task<bool> SoftDeleteAsync(int id)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = @"
            //     UPDATE dbo.Books
            //     SET IsActive = 0, UpdatedAt = SYSDATETIME()
            //     WHERE BookId = @Id;";
            string sql = @"
                UPDATE Books
                SET IsActive = 0, UpdatedAt = NOW()
                WHERE BookId = @Id;";
            int rowsAffected = await connection.ExecuteAsync(sql, new { Id = id });
            return rowsAffected > 0;
        }

        public async Task<List<int>> GetBookAuthorIdsAsync(int bookId)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT AuthorId FROM dbo.BookAuthors WHERE BookId = @BookId ORDER BY AuthorOrder ASC;";
            string sql = "SELECT AuthorId FROM BookAuthors WHERE BookId = @BookId ORDER BY AuthorOrder ASC;";
            var ids = await connection.QueryAsync<int>(sql, new { BookId = bookId });
            return ids.AsList();
        }

        public async Task<List<int>> GetBookCategoryIdsAsync(int bookId)
        {
            using var connection = _dbHelper.GetConnection();
            // string sql = "SELECT CategoryId FROM dbo.BookCategories WHERE BookId = @BookId;";
            string sql = "SELECT CategoryId FROM BookCategories WHERE BookId = @BookId;";
            var ids = await connection.QueryAsync<int>(sql, new { BookId = bookId });
            return ids.AsList();
        }

        public async Task SaveBookAuthorsAsync(int bookId, List<int> authorIds)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();
            try
            {
                // await connection.ExecuteAsync(
                //     "DELETE FROM dbo.BookAuthors WHERE BookId = @BookId;",
                //     new { BookId = bookId }, transaction);
                await connection.ExecuteAsync(
                    "DELETE FROM BookAuthors WHERE BookId = @BookId;",
                    new { BookId = bookId }, transaction);

                if (authorIds != null && authorIds.Count > 0)
                {
                    // string insertSql = @"
                    //     INSERT INTO dbo.BookAuthors (BookId, AuthorId, AuthorOrder)
                    //     VALUES (@BookId, @AuthorId, @AuthorOrder);";
                    string insertSql = @"
                        INSERT INTO BookAuthors (BookId, AuthorId, AuthorOrder)
                        VALUES (@BookId, @AuthorId, @AuthorOrder);";
                    for (int i = 0; i < authorIds.Count; i++)
                    {
                        await connection.ExecuteAsync(insertSql, new
                        {
                            BookId = bookId,
                            AuthorId = authorIds[i],
                            AuthorOrder = (short)(i + 1)
                        }, transaction);
                    }
                }
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task SaveBookCategoriesAsync(int bookId, List<int> categoryIds)
        {
            using var connection = _dbHelper.GetConnection();
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();
            try
            {
                // await connection.ExecuteAsync(
                //     "DELETE FROM dbo.BookCategories WHERE BookId = @BookId;",
                //     new { BookId = bookId }, transaction);
                await connection.ExecuteAsync(
                    "DELETE FROM BookCategories WHERE BookId = @BookId;",
                    new { BookId = bookId }, transaction);

                if (categoryIds != null && categoryIds.Count > 0)
                {
                    // string insertSql = @"
                    //     INSERT INTO dbo.BookCategories (BookId, CategoryId)
                    //     VALUES (@BookId, @CategoryId);";
                    string insertSql = @"
                        INSERT INTO BookCategories (BookId, CategoryId)
                        VALUES (@BookId, @CategoryId);";
                    foreach (var catId in categoryIds)
                    {
                        await connection.ExecuteAsync(insertSql, new
                        {
                            BookId = bookId,
                            CategoryId = catId
                        }, transaction);
                    }
                }
                transaction.Commit();
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }
    }
}