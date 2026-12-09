namespace Litoral.Net
{
    /// <summary>F3 parte D: lo que una ventana pide sobre el arresto (mensaje <see cref="MessageType.ArrestRequest"/>).</summary>
    public enum ArrestRequestKind : byte
    {
        None = 0,
        /// <summary>El saldo de la cuenta del banco (lo lleva la ventana hasta F4).</summary>
        Balance = 1,
        /// <summary>El esposado ofrece coima (el monto).</summary>
        Offer = 2,
        /// <summary>El policía acepta la coima que le ofrecen.</summary>
        Accept = 3,
        /// <summary>El policía la rechaza.</summary>
        Reject = 4,
    }
}
