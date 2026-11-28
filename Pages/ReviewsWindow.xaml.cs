using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.EntityFrameworkCore;
using UP01_Chernenkaya_Book.Helpers;
using UP01_Chernenkaya_Book.Models;

namespace UP01_Chernenkaya_Book.Pages;

/// <summary>
/// Модель представления отдельного отзыва клиента для отображения в списке.
/// </summary>
public class ReviewDisplayItem
{
    public int ReviewId { get; set; }
    public int UserId { get; set; }
    public string AuthorName { get; set; } = "";
    public int Rating { get; set; }
    public string Comment { get; set; } = "";
    public string DateText { get; set; } = "";
    public string StarsText => new string('★', Rating) + new string('☆', Math.Max(0, 5 - Rating)) + $" ({Rating}/5)";
    public Visibility DeleteVisibility { get; set; }
}

/// <summary>
/// Окно просмотра отзывов клиентов и публикации собственного отзыва с пересчетом среднего рейтинга.
/// </summary>
public partial class ReviewsWindow : Window
{
    private readonly int _accommodationId;
    private int _selectedRating = 5;
    private readonly Button[] _starButtons;

    /// <summary>
    /// Признак того, что список отзывов изменился и каталог необходимо обновить.
    /// </summary>
    public bool ReviewsChanged { get; private set; }

    /// <summary>
    /// Конструктор окна отзывов для выбранного объекта размещения.
    /// </summary>
    /// <param name="accommodation">Объект размещения, для которого открываются отзывы.</param>
    public ReviewsWindow(Accommodation accommodation)
    {
        InitializeComponent();
        _accommodationId = accommodation.AccommodationId;
        _starButtons = new[] { BtnStar1, BtnStar2, BtnStar3, BtnStar4, BtnStar5 };

        TxtHotelName.Text = accommodation.Name;
        TxtHotelLocation.Text = $"📍 {accommodation.City?.CityName ?? "Город не указан"}, {accommodation.Address}";

        if (SessionContext.IsAuthenticated)
        {
            PanelAddReview.Visibility = Visibility.Visible;
            TxtAuthHint.Visibility = Visibility.Collapsed;
        }
        else
        {
            PanelAddReview.Visibility = Visibility.Collapsed;
            TxtAuthHint.Visibility = Visibility.Visible;
        }

        UpdateStarButtonsVisual();
        LoadReviews();
    }

    /// <summary>
    /// Загружает отзывы по объекту из базы данных и вычисляет средний рейтинг.
    /// </summary>
    private void LoadReviews()
    {
        try
        {
            using var db = new BookingDbContext();
            var reviews = db.Reviews
                .Include(r => r.User)
                .Where(r => r.AccommodationId == _accommodationId)
                .OrderByDescending(r => r.CreatedAt)
                .AsNoTracking()
                .ToList();

            if (reviews.Count > 0)
            {
                double avg = Math.Round(reviews.Average(r => r.Rating), 1);
                TxtAverageRating.Text = $"{avg:F1}";
                TxtReviewsCount.Text = FormatReviewsCount(reviews.Count);
                TxtEmptyReviews.Visibility = Visibility.Collapsed;
            }
            else
            {
                TxtAverageRating.Text = "—";
                TxtReviewsCount.Text = "0 отзывов";
                TxtEmptyReviews.Visibility = Visibility.Visible;
            }

            int? activeUserId = SessionContext.ActiveUser?.UserId;
            bool isAdmin = SessionContext.IsAdministrator;

            var displayItems = reviews.Select(r => new ReviewDisplayItem
            {
                ReviewId = r.ReviewId,
                UserId = r.UserId,
                AuthorName = r.User?.Fio ?? "Гость",
                Rating = r.Rating,
                Comment = string.IsNullOrWhiteSpace(r.Comment) ? "Без текстового комментария" : r.Comment,
                DateText = r.CreatedAt.ToString("dd.MM.yyyy HH:mm"),
                DeleteVisibility = (isAdmin || (activeUserId.HasValue && r.UserId == activeUserId.Value))
                    ? Visibility.Visible
                    : Visibility.Collapsed
            }).ToList();

            IcReviews.ItemsSource = displayItems;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка загрузки отзывов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private static string FormatReviewsCount(int count)
    {
        int rem100 = count % 100;
        int rem10 = count % 10;
        if (rem100 >= 11 && rem100 <= 14) return $"{count} отзывов";
        if (rem10 == 1) return $"{count} отзыв";
        if (rem10 >= 2 && rem10 <= 4) return $"{count} отзыва";
        return $"{count} отзывов";
    }

    /// <summary>
    /// Обновляет визуальное состояние кнопок-звезд в соответствии с выбранной оценкой.
    /// </summary>
    private void UpdateStarButtonsVisual()
    {
        var activeBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#F59E0B"));
        var inactiveBrush = TryFindResource("SurfaceColor") as Brush ?? Brushes.Gray;
        var inactiveBorder = TryFindResource("BorderBrushColor") as Brush ?? Brushes.Gray;
        var mutedForeground = TryFindResource("MutedTextColor") as Brush ?? Brushes.Gray;

        for (int i = 0; i < _starButtons.Length; i++)
        {
            bool selected = (i + 1) <= _selectedRating;
            _starButtons[i].Background = selected ? activeBrush : inactiveBrush;
            _starButtons[i].Foreground = selected ? Brushes.White : mutedForeground;
            _starButtons[i].BorderBrush = selected ? activeBrush : inactiveBorder;
            _starButtons[i].BorderThickness = new Thickness(1);
        }

        TxtSelectedRating.Text = $"{_selectedRating} из 5";
    }

    /// <summary>
    /// Обработчик выбора оценки от 1 до 5 звезд.
    /// </summary>
    private void BtnStar_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int stars))
        {
            _selectedRating = Math.Clamp(stars, 1, 5);
            UpdateStarButtonsVisual();
        }
    }

    /// <summary>
    /// Сохраняет новый отзыв пользователя в базу данных и пересчитывает рейтинг объекта.
    /// </summary>
    private void BtnSubmitReview_Click(object sender, RoutedEventArgs e)
    {
        if (!SessionContext.IsAuthenticated || SessionContext.ActiveUser == null)
        {
            MessageBox.Show("Для публикации отзыва необходимо войти в систему.", "Требуется авторизация", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string comment = TxtComment.Text.Trim();
        if (string.IsNullOrWhiteSpace(comment))
        {
            MessageBox.Show("Пожалуйста, напишите текст отзыва перед публикацией.", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            using var db = new BookingDbContext();
            var review = new Review
            {
                AccommodationId = _accommodationId,
                UserId = SessionContext.ActiveUser.UserId,
                Rating = _selectedRating,
                Comment = comment,
                CreatedAt = DateTime.Now
            };

            db.Reviews.Add(review);
            db.SaveChanges();

            TxtComment.Text = string.Empty;
            _selectedRating = 5;
            UpdateStarButtonsVisual();
            ReviewsChanged = true;

            LoadReviews();
            MessageBox.Show("Ваш отзыв опубликован! Средняя оценка объекта автоматически пересчитана.", "Спасибо за отзыв", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Ошибка при сохранении отзыва: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    /// <summary>
    /// Удаляет отзыв из базы данных (доступно автору отзыва или администратору).
    /// </summary>
    private void BtnDeleteReview_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.DataContext is ReviewDisplayItem item)
        {
            var confirm = MessageBox.Show(
                "Удалить выбранный отзыв? Средняя оценка объекта будет пересчитана.",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using var db = new BookingDbContext();
                var entity = db.Reviews.Find(item.ReviewId);
                if (entity != null)
                {
                    db.Reviews.Remove(entity);
                    db.SaveChanges();
                    ReviewsChanged = true;
                    LoadReviews();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка удаления отзыва: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }

    /// <summary>
    /// Закрывает окно отзывов.
    /// </summary>
    private void BtnClose_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = ReviewsChanged;
        Close();
    }
}
