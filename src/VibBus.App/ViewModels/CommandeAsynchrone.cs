using System;
using System.Threading.Tasks;
using System.Windows.Input;

namespace VibBus.App.ViewModels
{
    public sealed class CommandeAsynchrone : ICommand
    {
        private readonly Func<Task> _executer;
        private readonly Func<bool> _peutExecuter;
        private bool _execution;

        public CommandeAsynchrone(Func<Task> executer, Func<bool> peutExecuter = null)
        {
            _executer = executer ?? throw new ArgumentNullException(nameof(executer));
            _peutExecuter = peutExecuter;
        }

        public event EventHandler CanExecuteChanged;

        public bool CanExecute(object parameter) => !_execution && (_peutExecuter?.Invoke() ?? true);

        public async void Execute(object parameter)
        {
            if (!CanExecute(parameter)) return;
            _execution = true;
            Actualiser();
            try
            {
                await _executer();
            }
            finally
            {
                _execution = false;
                Actualiser();
            }
        }

        public void Actualiser() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
