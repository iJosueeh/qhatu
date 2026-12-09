namespace Qhatu.Api.Domain.Enums;

/// <summary>Rol de usuario dentro de Qhatu.</summary>
public enum UserRole
{
    /// <summary>Estudiante universitario (comprador y/o vendedor).</summary>
    Student,

    /// <summary>Administrador de plataforma.</summary>
    Admin
}

/// <summary>Clasificación de categoría en el ecosistema Qhatu.</summary>
public enum CategoryType
{
    /// <summary>Producto físico.</summary>
    Product,

    /// <summary>Material académico (guías, libros, laboratorio).</summary>
    Academic,

    /// <summary>Servicio estudiantil (asesorías, tutorías).</summary>
    Service
}

/// <summary>Tipo de token de verificación o recuperación.</summary>
public enum TokenType
{
    /// <summary>Token de verificación de correo institucional.</summary>
    EmailVerification,

    /// <summary>Token de restablecimiento de contraseña.</summary>
    PasswordReset
}

/// <summary>Estado del ciclo de vida de un producto.</summary>
public enum ProductStatus
{
    /// <summary>Borrador no publicado.</summary>
    Draft,

    /// <summary>Activo y visible en catálogo.</summary>
    Active,

    /// <summary>Pausado temporalmente por el vendedor.</summary>
    Paused,

    /// <summary>Sin stock disponible.</summary>
    OutOfStock,

    /// <summary>Eliminado lógicamente.</summary>
    Deleted
}

/// <summary>Método de pago soportado por el modelo de dominio.</summary>
public enum PaymentMethod
{
    /// <summary>Pago contraentrega vía Yape.</summary>
    Yape,

    /// <summary>Pago contraentrega vía Plin.</summary>
    Plin,

    /// <summary>Pago contraentrega en efectivo.</summary>
    Cash,

    /// <summary>Pasarela de tarjeta (diferido a Fase 2).</summary>
    Card
}

/// <summary>Estado del pedido contraentrega.</summary>
public enum OrderStatus
{
    /// <summary>Creado, pendiente de confirmación de cita por el vendedor.</summary>
    PendingAppointment,

    /// <summary>Cita confirmada para entrega presencial.</summary>
    Confirmed,

    /// <summary>Entregado y validado con OTP/QR.</summary>
    Delivered,

    /// <summary>Cancelado (por usuario o NoShow).</summary>
    Cancelled
}

/// <summary>Estado de la cita presencial vinculada 1:1 a un pedido.</summary>
public enum AppointmentStatus
{
    /// <summary>Esperando confirmación del vendedor.</summary>
    Pending,

    /// <summary>Confirmada con bloque horario reservado.</summary>
    Confirmed,

    /// <summary>Completada exitosamente mediante OTP/QR.</summary>
    Completed,

    /// <summary>Inasistencia reportada tras vencer el bloque horario.</summary>
    NoShow
}

/// <summary>Resultado de un evento registrado en security_audit_logs.</summary>
public enum SecurityAuditOutcome
{
    /// <summary>Operación autorizada y exitosa.</summary>
    Success,

    /// <summary>Acceso denegado (ej. IDOR / falta de permisos).</summary>
    Denied,

    /// <summary>Operación bloqueada por política o rate limit.</summary>
    Blocked,

    /// <summary>Fallo de validación o autenticación.</summary>
    Failure
}
