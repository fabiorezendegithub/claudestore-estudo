START TRANSACTION;
ALTER TABLE "Transaction" DROP CONSTRAINT "FK_Transaction_Category_CategoryId";

ALTER TABLE "Transaction" ADD CONSTRAINT "FK_Transaction_Category_CategoryId" FOREIGN KEY ("CategoryId") REFERENCES "Category" ("Id") ON DELETE CASCADE;

DELETE FROM "__EFMigrationsHistory"
WHERE "MigrationId" = '20261218213047_ChangeTransactionCategoryFkToRestrict';

COMMIT;

