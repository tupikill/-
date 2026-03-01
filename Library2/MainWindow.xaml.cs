using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace LibraryApp
{
    public partial class MainWindow : Window, INotifyPropertyChanged
    {
        // Модели данных (все внутри окна)
        private ObservableCollection<Book> books = new ObservableCollection<Book>();
        private ObservableCollection<Reader> readers = new ObservableCollection<Reader>();
        private ObservableCollection<Issue> issues = new ObservableCollection<Issue>();
        private ObservableCollection<Fine> fines = new ObservableCollection<Fine>();
        private ObservableCollection<InventoryItem> inventoryItems = new ObservableCollection<InventoryItem>();

        // Счетчики для ID
        private int nextBookId = 1;
        private int nextReaderId = 1;
        private int nextIssueId = 1;
        private int nextFineId = 1;

        public event PropertyChangedEventHandler PropertyChanged;

        public MainWindow()
        {
            InitializeComponent();
            LoadSampleData();
            RefreshAllBindings();
            DataContext = this;
        }

        // ---------- КНИГИ ----------
        private void BtnAddBook_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtBookTitle.Text) || string.IsNullOrWhiteSpace(TxtBookAuthor.Text))
            {
                MessageBox.Show("Введите название и автора книги", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var book = new Book
            {
                Id = nextBookId++,
                Title = TxtBookTitle.Text.Trim(),
                Author = TxtBookAuthor.Text.Trim(),
                Year = TxtBookYear.Text.Trim(),
                ISBN = TxtBookISBN.Text.Trim(),
                IsAvailable = true
            };
            books.Add(book);
            ClearBookFields();
            RefreshBooksList();
            UpdateBookStats();
            UpdateComboBoxes();
        }

        private void BtnDeleteBook_Click(object sender, RoutedEventArgs e)
        {
            var selected = ListBooks.SelectedItem as Book;
            if (selected != null)
            {
                if (issues.Any(i => i.BookId == selected.Id && i.ReturnDate == null))
                {
                    MessageBox.Show("Нельзя удалить книгу, которая выдана читателю", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                books.Remove(selected);
                RefreshBooksList();
                UpdateBookStats();
                UpdateComboBoxes();
            }
        }

        private void RefreshBooksList()
        {
            ListBooks.ItemsSource = null;
            ListBooks.ItemsSource = books;
        }

        private void UpdateBookStats()
        {
            int total = books.Count;
            int available = books.Count(b => b.IsAvailable);
            int issued = total - available;
            TxtBookStats.Text = $"Всего книг: {total}\nДоступно: {available}\nВыдано: {issued}";
        }

        private void ClearBookFields()
        {
            TxtBookTitle.Clear();
            TxtBookAuthor.Clear();
            TxtBookYear.Clear();
            TxtBookISBN.Clear();
        }

        // ---------- ЧИТАТЕЛИ ----------
        private void BtnAddReader_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtReaderName.Text))
            {
                MessageBox.Show("Введите ФИО читателя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var reader = new Reader
            {
                Id = nextReaderId++,
                Name = TxtReaderName.Text.Trim(),
                Email = TxtReaderEmail.Text.Trim(),
                Phone = TxtReaderPhone.Text.Trim()
            };
            readers.Add(reader);
            ClearReaderFields();
            RefreshReadersList();
            UpdateReaderStats();
            UpdateComboBoxes();
        }

        private void BtnDeleteReader_Click(object sender, RoutedEventArgs e)
        {
            var selected = ListReaders.SelectedItem as Reader;
            if (selected != null)
            {
                if (issues.Any(i => i.ReaderId == selected.Id && i.ReturnDate == null))
                {
                    MessageBox.Show("У читателя есть невозвращенные книги", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }
                readers.Remove(selected);
                RefreshReadersList();
                UpdateReaderStats();
                UpdateComboBoxes();
            }
        }

        private void RefreshReadersList()
        {
            ListReaders.ItemsSource = null;
            ListReaders.ItemsSource = readers;
        }

        private void UpdateReaderStats()
        {
            int total = readers.Count;
            int active = issues.Count(i => i.ReturnDate == null);
            TxtReaderStats.Text = $"Всего читателей: {total}\nАктивных выдач: {active}";
        }

        private void ClearReaderFields()
        {
            TxtReaderName.Clear();
            TxtReaderEmail.Clear();
            TxtReaderPhone.Clear();
        }

        // ---------- ВЫДАЧИ ----------
        private void BtnIssueBook_Click(object sender, RoutedEventArgs e)
        {
            var book = CmbIssueBook.SelectedItem as Book;
            var reader = CmbIssueReader.SelectedItem as Reader;

            if (book == null || reader == null)
            {
                MessageBox.Show("Выберите книгу и читателя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!book.IsAvailable)
            {
                MessageBox.Show("Эта книга уже выдана", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var issue = new Issue
            {
                Id = nextIssueId++,
                BookId = book.Id,
                ReaderId = reader.Id,
                IssueDate = DateIssue.SelectedDate ?? DateTime.Now,
                BookTitle = book.Title,
                ReaderName = reader.Name
            };

            book.IsAvailable = false;
            issues.Add(issue);
            RefreshIssuesList();
            UpdateBookStats();
            UpdateReaderStats();
            UpdateComboBoxes();
        }

        private void BtnReturnBook_Click(object sender, RoutedEventArgs e)
        {
            var selectedIssue = CmbReturnIssue.SelectedItem as Issue;
            if (selectedIssue == null)
            {
                MessageBox.Show("Выберите выдачу для возврата", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            selectedIssue.ReturnDate = DateReturn.SelectedDate ?? DateTime.Now;
            var book = books.FirstOrDefault(b => b.Id == selectedIssue.BookId);
            if (book != null)
                book.IsAvailable = true;

            RefreshIssuesList();
            UpdateBookStats();
            UpdateReaderStats();
            UpdateComboBoxes();

            // Проверка на просрочку (условно 14 дней)
            if ((selectedIssue.ReturnDate.Value - selectedIssue.IssueDate).Days > 14)
            {
                MessageBox.Show("Книга возвращена с опозданием! Рекомендуется начислить штраф.", "Просрочка", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void RefreshIssuesList()
        {
            ListIssues.ItemsSource = null;
            ListIssues.ItemsSource = issues.Where(i => i.ReturnDate == null).ToList();

            // Для комбобокса возврата показываем только активные выдачи
            CmbReturnIssue.ItemsSource = null;
            CmbReturnIssue.ItemsSource = issues.Where(i => i.ReturnDate == null).ToList();

            // Для штрафов показываем завершенные выдачи без штрафа (упрощенно - все завершенные)
            CmbFineIssue.ItemsSource = null;
            CmbFineIssue.ItemsSource = issues.Where(i => i.ReturnDate != null && !fines.Any(f => f.IssueId == i.Id)).ToList();
        }

        // ---------- ШТРАФЫ ----------
        private void BtnAddFine_Click(object sender, RoutedEventArgs e)
        {
            var issue = CmbFineIssue.SelectedItem as Issue;
            if (issue == null)
            {
                MessageBox.Show("Выберите выдачу", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(TxtFineAmount.Text, out decimal amount) || amount <= 0)
            {
                MessageBox.Show("Введите корректную сумму штрафа", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var fine = new Fine
            {
                Id = nextFineId++,
                IssueId = issue.Id,
                Amount = amount,
                ReaderName = issue.ReaderName,
                BookTitle = issue.BookTitle,
                DateAssigned = DateTime.Now
            };
            fines.Add(fine);
            RefreshFinesList();
            TxtFineAmount.Clear();
            UpdateComboBoxes();
        }

        private void RefreshFinesList()
        {
            ListFines.ItemsSource = null;
            ListFines.ItemsSource = fines;
        }

        // ---------- ИНВЕНТАРИЗАЦИЯ ----------
        private void BtnStartInventory_Click(object sender, RoutedEventArgs e)
        {
            inventoryItems.Clear();
            foreach (var book in books)
            {
                inventoryItems.Add(new InventoryItem
                {
                    Id = book.Id,
                    Title = book.Title,
                    Author = book.Author,
                    InStockExpected = book.IsAvailable,
                    InStockActual = book.IsAvailable, // начальное предположение
                    Discrepancy = "Нет"
                });
            }
            GridInventory.ItemsSource = null;
            GridInventory.ItemsSource = inventoryItems;
            BtnFixInventory.IsEnabled = true;
        }

        private void BtnFixInventory_Click(object sender, RoutedEventArgs e)
        {
            // Обновляем статус наличия на основе фактических данных
            foreach (var inv in inventoryItems)
            {
                var book = books.FirstOrDefault(b => b.Id == inv.Id);
                if (book != null)
                {
                    // Если фактическое наличие не совпадает с ожидаемым
                    if (book.IsAvailable != inv.InStockActual)
                    {
                        book.IsAvailable = inv.InStockActual;
                        // Если книга была выдана, но отмечена как на месте - требуется закрыть выдачу (упрощенно)
                        var activeIssue = issues.FirstOrDefault(i => i.BookId == book.Id && i.ReturnDate == null);
                        if (!inv.InStockActual && activeIssue == null)
                        {
                            // Книги нет, но и не выдана - странно, создадим запись о потере (упрощенно)
                            MessageBox.Show($"Книга '{book.Title}' отсутствует, но не числится выданной. Требуется проверка.", "Расхождение", MessageBoxButton.OK, MessageBoxImage.Warning);
                        }
                        else if (inv.InStockActual && activeIssue != null)
                        {
                            // Книга на месте, но числится выданной - автоматически возвращаем
                            activeIssue.ReturnDate = DateTime.Now;
                        }
                    }
                }
            }

            UpdateBookStats();
            UpdateReaderStats();
            RefreshIssuesList();
            RefreshBooksList();
            BtnFixInventory.IsEnabled = false;
            MessageBox.Show("Инвентаризация завершена. Расхождения исправлены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ---------- ОБЩИЕ МЕТОДЫ ----------
        private void UpdateComboBoxes()
        {
            CmbIssueBook.ItemsSource = null;
            CmbIssueBook.ItemsSource = books.Where(b => b.IsAvailable).ToList();

            CmbIssueReader.ItemsSource = null;
            CmbIssueReader.ItemsSource = readers;

            RefreshIssuesList();
            RefreshFinesList();
        }

        private void RefreshAllBindings()
        {
            RefreshBooksList();
            RefreshReadersList();
            RefreshIssuesList();
            RefreshFinesList();
            UpdateBookStats();
            UpdateReaderStats();
            UpdateComboBoxes();
        }

        private void LoadSampleData()
        {
            // Начальные данные
            books.Add(new Book { Id = nextBookId++, Title = "Война и мир", Author = "Лев Толстой", Year = "1869", ISBN = "978-5-17-123456-7", IsAvailable = true });
            books.Add(new Book { Id = nextBookId++, Title = "Преступление и наказание", Author = "Фёдор Достоевский", Year = "1866", ISBN = "978-5-04-123789-4", IsAvailable = true });
            books.Add(new Book { Id = nextBookId++, Title = "Мастер и Маргарита", Author = "Михаил Булгаков", Year = "1967", ISBN = "978-5-389-12345-6", IsAvailable = false });

            readers.Add(new Reader { Id = nextReaderId++, Name = "Иванов Иван Иванович", Email = "ivanov@mail.ru", Phone = "+7 (123) 456-78-90" });
            readers.Add(new Reader { Id = nextReaderId++, Name = "Петрова Мария Сергеевна", Email = "petrova@mail.ru", Phone = "+7 (987) 654-32-10" });

            issues.Add(new Issue
            {
                Id = nextIssueId++,
                BookId = 3,
                ReaderId = 1,
                IssueDate = DateTime.Now.AddDays(-10),
                BookTitle = "Мастер и Маргарита",
                ReaderName = "Иванов Иван Иванович"
            });

            books.First(b => b.Id == 3).IsAvailable = false;
        }
    }

    // Классы данных (внутри того же файла .xaml.cs, но можно оставить здесь для наглядности)
    public class Book : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public string Year { get; set; }
        public string ISBN { get; set; }
        private bool isAvailable;
        public bool IsAvailable
        {
            get { return isAvailable; }
            set { isAvailable = value; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsAvailable))); }
        }
        public string Display => $"{Title} / {Author} ({(IsAvailable ? "доступна" : "выдана")})";
        public event PropertyChangedEventHandler PropertyChanged;
        public bool IsSelected { get; set; }
    }

    public class Reader : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Display => $"{Name} (тел: {Phone})";
        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class Issue : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public int BookId { get; set; }
        public int ReaderId { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime? ReturnDate { get; set; }
        public string BookTitle { get; set; }
        public string ReaderName { get; set; }
        public string Display => $"📕 {BookTitle} -> {ReaderName} | Выдана: {IssueDate:d} {(ReturnDate.HasValue ? "| Возвращена: " + ReturnDate.Value.ToShortDateString() : "| НЕ ВОЗВРАЩЕНА")}";
        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class Fine : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public int IssueId { get; set; }
        public decimal Amount { get; set; }
        public string ReaderName { get; set; }
        public string BookTitle { get; set; }
        public DateTime DateAssigned { get; set; }
        public string Display => $"💰 {ReaderName} за книгу '{BookTitle}' - {Amount} руб. ({DateAssigned:d})";
        public event PropertyChangedEventHandler PropertyChanged;
    }

    public class InventoryItem : INotifyPropertyChanged
    {
        public int Id { get; set; }
        public string Title { get; set; }
        public string Author { get; set; }
        public bool InStockExpected { get; set; }
        private bool inStockActual;
        public bool InStockActual
        {
            get { return inStockActual; }
            set
            {
                inStockActual = value;
                Discrepancy = (InStockExpected == inStockActual) ? "Нет" : "Расхождение!";
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InStockActual)));
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Discrepancy)));
            }
        }
        public string Discrepancy { get; set; } = "Нет";
        public event PropertyChangedEventHandler PropertyChanged;
    }
}
