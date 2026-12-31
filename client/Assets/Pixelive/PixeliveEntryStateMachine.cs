using System;

namespace Pixelive
{
    public enum PixeliveAppState
    {
        Title,
        RoleSelect,
        Connecting,
        InTown,
        Disconnected,
    }

    /// <summary>
    /// Decoupled entry & connection state machine:
    /// Title -> RoleSelect -> Connecting -> InTown / Disconnected.
    /// Preserves roleId and nickname across disconnects and retries.
    /// </summary>
    public sealed class PixeliveEntryStateMachine
    {
        public PixeliveAppState State { get; private set; } = PixeliveAppState.Title;
        public string SelectedRoleId { get; private set; } = PixeliveRoles.Boy;
        public string Nickname { get; private set; } = string.Empty;
        public PixeliveTailorCard TailorCard { get; private set; } = PixeliveAppearanceCatalog.DefaultCard();
        public string CompactAppearance =>
            PixeliveAppearanceCatalog.EncodeCompact(SelectedRoleId, TailorCard != null
                ? (SelectedRoleId == PixeliveRoles.Girl ? TailorCard.Girl.Outfit : TailorCard.Boy.Outfit)
                : PixeliveAppearanceCatalog.DefaultOutfit(0));
        public string DisconnectReason { get; private set; } = string.Empty;
        public bool IsBusy { get; private set; }

        public event Action<PixeliveAppState, PixeliveAppState> StateChanged;

        public void SetInitialNickname(string nickname)
        {
            Nickname = nickname ?? string.Empty;
        }

        public void SelectRole(string roleId)
        {
            SelectedRoleId = PixeliveRoles.Normalize(roleId);
            if (TailorCard != null)
                TailorCard.Active = PixeliveAppearanceCatalog.CharacterIndex(SelectedRoleId);
        }

        public void ApplyTailorCard(PixeliveTailorCard card)
        {
            TailorCard = PixeliveAppearanceCatalog.SanitizeCard(card);
            SelectedRoleId = PixeliveAppearanceCatalog.RoleIdFromIndex(TailorCard.Active);
            Nickname = TailorCard.Nickname ?? string.Empty;
        }

        public void SetNickname(string nickname)
        {
            Nickname = nickname ?? string.Empty;
        }

        public void SetBusy(bool busy)
        {
            IsBusy = busy;
        }

        public bool GoToRoleSelect()
        {
            if (IsBusy) return false;
            if (State != PixeliveAppState.Title && State != PixeliveAppState.Disconnected && State != PixeliveAppState.InTown)
                return false;
            DisconnectReason = string.Empty;
            TransitionTo(PixeliveAppState.RoleSelect);
            return true;
        }

        public bool GoToTitle()
        {
            if (IsBusy) return false;
            if (State != PixeliveAppState.RoleSelect && State != PixeliveAppState.Disconnected)
                return false;
            DisconnectReason = string.Empty;
            TransitionTo(PixeliveAppState.Title);
            return true;
        }

        public bool BeginConnecting()
        {
            if (IsBusy) return false;
            if (State != PixeliveAppState.RoleSelect && State != PixeliveAppState.Disconnected)
                return false;
            DisconnectReason = string.Empty;
            IsBusy = true;
            TransitionTo(PixeliveAppState.Connecting);
            return true;
        }

        public void MarkConnected()
        {
            IsBusy = false;
            DisconnectReason = string.Empty;
            TransitionTo(PixeliveAppState.InTown);
        }

        public void MarkDisconnected(string reason)
        {
            IsBusy = false;
            DisconnectReason = string.IsNullOrEmpty(reason) ? "连接已中断" : reason;
            TransitionTo(PixeliveAppState.Disconnected);
        }

        private void TransitionTo(PixeliveAppState next)
        {
            if (State == next) return;
            var prev = State;
            State = next;
            StateChanged?.Invoke(prev, next);
        }
    }
}
