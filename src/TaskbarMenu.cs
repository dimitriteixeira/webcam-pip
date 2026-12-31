using System;
using System.Linq;
using System.Windows.Shell;

namespace WebcamPip
{
    /// <summary>
    /// Itens que aparecem ao clicar com o botão direito no ícone da barra de tarefas. O Windows não aceita um menu
    /// próprio ali, só esta lista: cada item abre o programa com "--acao", que repassa o pedido ao que já está rodando.
    /// </summary>
    internal static class TaskbarMenu
    {
        public sealed class Item
        {
            public string Id, Title;
            public Action<App> Run;
        }

        private static readonly Item Separator = new Item();

        private static readonly Item[] Items =
        {
            new Item { Id = "menu", Title = "Abrir menu completo", Run = a => { a.SetVisible(true); a.OpenMenu(); } },
            new Item { Id = "mostrar", Title = "Mostrar ou ocultar webcam", Run = a => a.ToggleVisible() },
            Separator,
            new Item { Id = "formato", Title = "Trocar formato", Run = a => { a.SetVisible(true); a.NextShape(); } },
            new Item { Id = "borda", Title = "Trocar borda", Run = a => { a.SetVisible(true); a.NextBorder(); } },
            new Item { Id = "cor", Title = "Trocar cor", Run = a => { a.SetVisible(true); a.NextColor(); } },
            new Item { Id = "filtro", Title = "Trocar filtro", Run = a => { a.SetVisible(true); a.NextFilter(); } },
            Separator,
            new Item { Id = "esquerda", Title = "Encaixar à esquerda", Run = a => { a.SetVisible(true); a.SetDock(DockSide.Esquerda); } },
            new Item { Id = "direita", Title = "Encaixar à direita", Run = a => { a.SetVisible(true); a.SetDock(DockSide.Direita); } },
            new Item { Id = "solto", Title = "Voltar ao modo solto", Run = a => { a.SetVisible(true); a.SetDock(DockSide.Solto); } },
            Separator,
            new Item { Id = "sair", Title = "Sair do Webcam PiP", Run = a => a.Quit() }
        };

        public static Item[] Actions { get { return Items.Where(i => i.Id != null).ToArray(); } }

        /// <summary>Entrega a lista ao Windows no idioma atual. Ela continua no ícone fixado com o programa fechado.</summary>
        public static void Update(App app, string extraArguments)
        {
            string exe = System.Reflection.Assembly.GetExecutingAssembly().Location;
            var list = new JumpList();
            foreach (var i in Items)
                list.JumpItems.Add(i.Id == null ? new JumpTask() : new JumpTask   // sem título, vira uma linha separadora
                {
                    Title = Lang.T(i.Title), ApplicationPath = exe, Arguments = "--acao " + i.Id + extraArguments, IconResourceIndex = -1
                });
            list.JumpItemsRejected += delegate(object s, JumpItemsRejectedEventArgs e) { Log.Write("Barra de tarefas: " + e.RejectedItems.Count + " itens recusados"); };
            try { JumpList.SetJumpList(app, list); list.Apply(); }
            catch (Exception ex) { Log.Write("Barra de tarefas: " + ex.Message.Trim()); }
        }
    }
}
