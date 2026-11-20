using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;

namespace UP01_Chernenkaya_Book.Models;

public partial class Accommodation
{
    public int AccommodationId { get; set; }

    public string Name { get; set; } = null!;

    public int TypeId { get; set; }

    public int CityId { get; set; }

    public string Address { get; set; } = null!;

    public int Rooms { get; set; }

    public int Capacity { get; set; }

    public decimal PricePerNight { get; set; }

    public string? Description { get; set; }

    public string? Photo { get; set; }

    public virtual City City { get; set; } = null!;

    public virtual ICollection<Room> RoomsNavigation { get; set; } = new List<Room>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual AccommodationType Type { get; set; } = null!;

    /// <summary>
    /// Средняя оценка объекта размещения, вычисляемая автоматически на основе отзывов клиентов.
    /// </summary>
    [NotMapped]
    public decimal? Rating => Reviews != null && Reviews.Count > 0
        ? Math.Round((decimal)Reviews.Average(r => r.Rating), 1)
        : null;

    /// <summary>
    /// Количество отзывов об объекте размещения.
    /// </summary>
    [NotMapped]
    public int ReviewsCount => Reviews?.Count ?? 0;

    /// <summary>
    /// Форматированное строковое представление рейтинга и количества отзывов.
    /// </summary>
    [NotMapped]
    public string RatingDisplay => ReviewsCount > 0
        ? $"★ {Rating:F1} ({ReviewsCount})"
        : "Нет отзывов";
}
