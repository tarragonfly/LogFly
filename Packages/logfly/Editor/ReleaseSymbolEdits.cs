using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LogFly.Editor
{
    [Serializable]
    internal sealed class ReleaseSymbolEdits
    {
        [SerializeField] private bool _isEdited;
        [SerializeField] private string _targetName;
        [SerializeField] private string[] _definedSymbols;
        [SerializeField] private EveryAreaKeeps _everyAreaKeeps;
        [SerializeField] private List<string> _keptAreaSymbols = new List<string>();

        public EveryAreaKeeps EveryAreaKeeps
        {
            get => _everyAreaKeeps;
            set
            {
                _everyAreaKeeps = value;
                _isEdited = true;
            }
        }

        public void ReadDefines(string targetName, IEnumerable<string> defines, bool isReadOnly = false)
        {
            string[] definedSymbols = ReleaseDefines.LogFlySymbols(defines);
            if (_isEdited && !isReadOnly && targetName == _targetName && definedSymbols.SequenceEqual(_definedSymbols))
            {
                return;
            }

            _isEdited = false;
            _targetName = targetName;
            _definedSymbols = definedSymbols;
            _everyAreaKeeps = ReleaseDefines.KeptByEveryArea(definedSymbols);
            _keptAreaSymbols = ReleaseDefines.AreaSymbols(definedSymbols).ToList();
        }

        public bool KeepsEveryCall(string areaSymbol)
        {
            return _keptAreaSymbols.Contains(areaSymbol);
        }

        public void SetKeepsEveryCall(string areaSymbol, bool keepsEveryCall)
        {
            _keptAreaSymbols.Remove(areaSymbol);
            if (keepsEveryCall)
            {
                _keptAreaSymbols.Add(areaSymbol);
            }

            _isEdited = true;
        }

        public string[] UnknownAreaSymbols(IEnumerable<string> defines, IEnumerable<LogArea> areas)
        {
            return ReleaseDefines.UnknownAreaSymbols(defines.Concat(_keptAreaSymbols), areas);
        }

        public bool HasChanges(IReadOnlyCollection<string> defines)
        {
            return _isEdited && !DefinesToApply(defines).SequenceEqual(defines);
        }

        public string[] DefinesToApply(IReadOnlyCollection<string> defines)
        {
            return ReleaseDefines.WithChoices(defines, _everyAreaKeeps, _keptAreaSymbols);
        }

        public void Revert()
        {
            _isEdited = false;
        }
    }
}
