namespace ClaudeStore.Core.Requests.Categories;

public class DeleteCategoryRequest : Request
{
        public long Id { get; set; }

        // Identificador numérico do usuário (claim NameIdentifier), usado só no registro de falha; 0 = não identificado.
        public long UserNumericId { get; set; }
}
