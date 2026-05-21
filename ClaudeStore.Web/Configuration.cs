using MudBlazor;

namespace ClaudeStore.Web;

public static class Configuration
{
    public const string HttpClientName = "ClaudeStore";
    public static string BackendUrl = "http://localhost:5000/";
    public static MudTheme Theme = new()
    {
        PaletteLight = new PaletteLight()
        {
            Primary = "#6F52ED",               // Roxo/Indigo vibrante da parte superior do gráfico do logo
            Secondary = "#0EA5E9",             // Azul Celeste/Ciano do detalhe inferior do logo
            Tertiary = "#3B82F6",              // Azul Royal da base do gráfico e mão do logo

            Background = "#F8FAFC",            // Fundo Off-White super moderno e limpo
            Surface = "#FFFFFF",               // Superfície dos cartões/conteúdos em branco puro

            AppbarBackground = "#FFFFFF",      // Appbar limpa em branco
            AppbarText = "#1E293B",            // Texto da Appbar em azul escuro navy

            TextPrimary = "#1E293B",           // Texto primário em azul escuro navy (cor exata de "Finance" no logo)
            TextSecondary = "#64748B",         // Texto secundário em Slate Gray (cor exata do subtexto "CONTROLE FINANCEIRO")
            TextDisabled = "#94A3B8",

            DrawerBackground = "#FFFFFF",      // Gaveta lateral limpa
            DrawerText = "#1E293B",
            DrawerIcon = "#64748B",

            PrimaryContrastText = "#FFFFFF",   // Texto branco sobre fundo primário para legibilidade
            SecondaryContrastText = "#FFFFFF"
        },
        PaletteDark = new PaletteDark()
        {
            Primary = "#8B75FF",               // Roxo/Indigo suavizado para o modo escuro
            Secondary = "#38BDF8",             // Azul Celeste mais luminoso para modo escuro
            Tertiary = "#60A5FA",              // Azul Royal mais luminoso

            Background = "#0B1120",            // Midnight Navy — fundo profundo azul-escuro
            Surface = "#152032",               // Dark Blue Slate — superfície elevada para cards

            AppbarBackground = "#1A0D35",      // Roxo escuro profundo — topo do gradiente do logo
            AppbarText = "#F8FAFC",

            TextPrimary = "#F8FAFC",           // Texto principal quase branco
            TextSecondary = "#94A3B8",         // Texto secundário
            TextDisabled = "#475569",

            DrawerBackground = "#0F172A",      // Drawer levemente mais escuro que a surface
            DrawerText = "#F8FAFC",
            DrawerIcon = "#94A3B8",

            PrimaryContrastText = "#FFFFFF",
            SecondaryContrastText = "#1E293B"
        },
        Typography = new Typography()
        {
            Default = new DefaultTypography()
            {
                FontFamily = new[] { "Poppins", "sans-serif" }
            }
        }
    };
}
