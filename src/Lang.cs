using System.Collections.Generic;

namespace WebcamPip
{
    internal enum Idioma { Portugues, Ingles, Espanhol }

    /// <summary>
    /// Textos da interface. A chave é o próprio texto em português, que é o padrão.
    /// Para um idioma novo: acrescente ao enum, uma coluna na tabela e o item no menu.
    /// </summary>
    internal static class Lang
    {
        public static Idioma Current = Idioma.Portugues;

        public static string T(string pt)
        {
            string[] other;
            if (Current == Idioma.Portugues || !Table.TryGetValue(pt, out other)) return pt;
            return other[(int)Current - 1];
        }

        private static readonly Dictionary<string, string[]> Table = new Dictionary<string, string[]>
        {
            // menu principal
            { "Mostrar webcam", new[] { "Show webcam", "Mostrar cámara web" } },
            { "Câmera", new[] { "Camera", "Cámara" } },
            { "Formato", new[] { "Shape", "Forma" } },
            { "Tamanho", new[] { "Size", "Tamaño" } },
            { "Posição", new[] { "Position", "Posición" } },
            { "Encaixar na tela", new[] { "Dock to screen", "Acoplar a la pantalla" } },
            { "Borda", new[] { "Border", "Borde" } },
            { "Cor", new[] { "Color", "Color" } },
            { "Sombra", new[] { "Shadow", "Sombra" } },
            { "Espelhar imagem", new[] { "Mirror image", "Reflejar imagen" } },
            { "Iniciar com o Windows", new[] { "Start with Windows", "Iniciar con Windows" } },
            { "Idioma", new[] { "Language", "Idioma" } },
            { "Sair", new[] { "Exit", "Salir" } },
            // formato e tamanho
            { "Circular", new[] { "Circle", "Circular" } },
            { "Arredondado", new[] { "Rounded", "Redondeado" } },
            { "Quadrado", new[] { "Square", "Cuadrado" } },
            { "Pequeno", new[] { "Small", "Pequeño" } },
            { "Médio", new[] { "Medium", "Mediano" } },
            { "Grande", new[] { "Large", "Grande" } },
            { "Extra grande", new[] { "Extra large", "Extragrande" } },
            // posição
            { "Superior esquerdo", new[] { "Top left", "Superior izquierda" } },
            { "Superior direito", new[] { "Top right", "Superior derecha" } },
            { "Centro", new[] { "Center", "Centro" } },
            { "Inferior esquerdo", new[] { "Bottom left", "Inferior izquierda" } },
            { "Inferior direito", new[] { "Bottom right", "Inferior derecha" } },
            // encaixe
            { "Solto", new[] { "Floating", "Flotante" } },
            { "Faixa à esquerda", new[] { "Left strip", "Franja izquierda" } },
            { "Faixa à direita", new[] { "Right strip", "Franja derecha" } },
            { "Largura: um quarto", new[] { "Width: one quarter", "Ancho: un cuarto" } },
            { "Largura: vertical 9:16", new[] { "Width: vertical 9:16", "Ancho: vertical 9:16" } },
            { "Largura: metade", new[] { "Width: half", "Ancho: mitad" } },
            { "Ajustar a outra janela sozinho", new[] { "Fit the other window automatically", "Ajustar la otra ventana automáticamente" } },
            // borda, cor e sombra
            { "Sem borda", new[] { "No border", "Sin borde" } },
            { "Lisa", new[] { "Solid", "Liso" } },
            { "Neon", new[] { "Neon", "Neón" } },
            { "Fina", new[] { "Thin", "Fino" } },
            { "Média", new[] { "Medium", "Medio" } },
            { "Grossa", new[] { "Thick", "Grueso" } },
            { "Animar", new[] { "Animate", "Animar" } },
            { "Branco", new[] { "White", "Blanco" } },
            { "Azul", new[] { "Blue", "Azul" } },
            { "Ciano", new[] { "Cyan", "Cian" } },
            { "Verde", new[] { "Green", "Verde" } },
            { "Amarelo", new[] { "Yellow", "Amarillo" } },
            { "Laranja", new[] { "Orange", "Naranja" } },
            { "Vermelho", new[] { "Red", "Rojo" } },
            { "Rosa", new[] { "Pink", "Rosa" } },
            { "Roxo", new[] { "Purple", "Morado" } },
            { "Cyberpunk", new[] { "Cyberpunk", "Cyberpunk" } },
            { "Pôr do sol", new[] { "Sunset", "Atardecer" } },
            { "Oceano", new[] { "Ocean", "Océano" } },
            { "Aurora", new[] { "Aurora", "Aurora" } },
            { "Fogo", new[] { "Fire", "Fuego" } },
            { "Arco-íris", new[] { "Rainbow", "Arcoíris" } },
            { "Sem sombra", new[] { "No shadow", "Sin sombra" } },
            { "Suave", new[] { "Soft", "Suave" } },
            { "Forte", new[] { "Strong", "Fuerte" } },
            { "Colorida (cor da borda)", new[] { "Colored (border color)", "De color (color del borde)" } },
            // balanço de branco e filtros
            { "Balanço de branco", new[] { "White balance", "Balance de blancos" } },
            { "Indisponível: a câmera não tem este ajuste\nou está em uso por outro programa", new[] {
                "Unavailable: the camera lacks this control\nor is in use by another program",
                "No disponible: la cámara no tiene este ajuste\no está en uso por otro programa" } },
            { "Automático", new[] { "Automatic", "Automático" } },
            { "Muito frio", new[] { "Very cool", "Muy frío" } },
            { "Frio", new[] { "Cool", "Frío" } },
            { "Neutro", new[] { "Neutral", "Neutro" } },
            { "Quente", new[] { "Warm", "Cálido" } },
            { "Muito quente", new[] { "Very warm", "Muy cálido" } },
            { "Filtro", new[] { "Filter", "Filtro" } },
            { "Natural", new[] { "Natural", "Natural" } },
            { "Vívido", new[] { "Vivid", "Vívido" } },
            { "Cinema", new[] { "Cinematic", "Cine" } },
            { "Retrô", new[] { "Retro", "Retro" } },
            { "Preto e branco", new[] { "Black and white", "Blanco y negro" } },
            // ícone da barra de tarefas
            { "Abrir menu completo", new[] { "Open full menu", "Abrir menú completo" } },
            { "Mostrar ou ocultar webcam", new[] { "Show or hide webcam", "Mostrar u ocultar cámara web" } },
            { "Trocar formato", new[] { "Change shape", "Cambiar forma" } },
            { "Trocar borda", new[] { "Change border", "Cambiar borde" } },
            { "Trocar cor", new[] { "Change color", "Cambiar color" } },
            { "Trocar filtro", new[] { "Change filter", "Cambiar filtro" } },
            { "Encaixar à esquerda", new[] { "Dock to the left", "Acoplar a la izquierda" } },
            { "Encaixar à direita", new[] { "Dock to the right", "Acoplar a la derecha" } },
            { "Voltar ao modo solto", new[] { "Back to floating", "Volver al modo flotante" } },
            { "Sair do Webcam PiP", new[] { "Exit Webcam PiP", "Salir de Webcam PiP" } },
            // avisos
            { "Nenhuma webcam encontrada", new[] { "No webcam found", "No se encontró ninguna cámara web" } },
            { "Esta câmera não oferece vídeo colorido", new[] { "This camera has no color video", "Esta cámara no ofrece video en color" } },
            { "Webcam em uso por outro programa", new[] { "Webcam in use by another program", "Cámara web en uso por otro programa" } },
            { "Não foi possível iniciar a webcam", new[] { "Could not start the webcam", "No se pudo iniciar la cámara web" } },
            { "A webcam foi desconectada", new[] { "The webcam was disconnected", "La cámara web se desconectó" } },
            { "A webcam parou de enviar imagem", new[] { "The webcam stopped sending video", "La cámara web dejó de enviar imagen" } },
            { "Webcam indisponível ou em uso por outro programa", new[] { "Webcam unavailable or in use by another program", "Cámara web no disponible o en uso por otro programa" } },
            { "O Windows bloqueou a webcam.\nLibere em Configurações › Privacidade › Câmera", new[] {
                "Windows blocked the webcam.\nAllow it in Settings › Privacy › Camera",
                "Windows bloqueó la cámara web.\nPermítela en Configuración › Privacidad › Cámara" } },
            { "Atalhos já usados por outro programa: ", new[] { "Shortcuts already used by another program: ", "Atajos ya usados por otro programa: " } }
        };
    }
}
