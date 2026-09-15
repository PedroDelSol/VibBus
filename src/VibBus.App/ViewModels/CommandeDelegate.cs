using System;
using System.Windows.Input;

namespace VibBus.App.ViewModels
{
    public sealed class CommandeDelegate : ICommand
    {
        private readonly Action<object> _executer;
        private readonly Predicate<object> _peutExecuter;

        public CommandeDelegate(Action executer, Func<bool> peutExecuter = null)
            : this(_ => executer(), peutExecuter == null ? (Predicate<object>)null : _ => peutExecuter())
        {
        }

        public CommandeDelegate(Action<object> executer, Predicate<object> peutExecuter = null)
        {
            _executer = executer ?? throw new ArgumentNullException(nameof(executer));
            _peutExecuter = peutExecuter;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter) => _peutExecuter?.Invoke(parameter) ?? true;

        public void Execute(object parameter) => _executer(parameter);

        public void Actualiser() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
