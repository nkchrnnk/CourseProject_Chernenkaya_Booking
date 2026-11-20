using System;
using System.Collections.Generic;

namespace UP01_Chernenkaya_Book.Models;

/// <summary>
/// Модель отзыва и оценки клиента по объекту размещения.
/// </summary>
public partial class Review
{
    public int ReviewId { get; set; }

    public int AccommodationId { get; set; }

    public int UserId { get; set; }

    public int Rating { get; set; }

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Accommodation Accommodation { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
