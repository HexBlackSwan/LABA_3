using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ShippingCompany
{
    public interface IPricingStrategy
    {
        double CalculatePrice(double basePrice);
        string GetStrategyDescription();
    }

    public class RegularPricingStrategy : IPricingStrategy
    {
        public double CalculatePrice(double basePrice) => basePrice;
        public string GetStrategyDescription() => "Обычный тариф (без скидки)";
    }

    public class DiscountPricingStrategy : IPricingStrategy
    {
        private readonly double discountPercent;

        public DiscountPricingStrategy(double discountPercent)
        {
            if (discountPercent < 0 || discountPercent > 100)
                throw new ArgumentException("Скидка должна быть в диапазоне 0-100%");

            this.discountPercent = discountPercent;
        }

        public double CalculatePrice(double basePrice)
            => basePrice * (1 - discountPercent / 100);

        public string GetStrategyDescription()
            => $"Тариф со скидкой {discountPercent}%";
    }

    public class TariffException : Exception
    {
        public TariffException(string message) : base(message) { }
    }

    public class InvalidPriceException : TariffException
    {
        public InvalidPriceException(double price)
            : base($"Недопустимая цена: {price}. Цена должна быть положительной.") { }
    }

    public class InvalidTariffNameException : TariffException
    {
        public InvalidTariffNameException(string name)
            : base($"Недопустимое название тарифа: '{name}'. Название не может быть пустым.") { }
    }

    public interface ITariff
    {
        string Name { get; }
        double BasePrice { get; }
        double GetFinalPrice();
        string GetTariffInfo();
    }

    public abstract class TariffBase : ITariff
    {
        private string name;
        private double basePrice;
        private readonly IPricingStrategy pricingStrategy;

        public string Name
        {
            get => name;
            private set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new InvalidTariffNameException(value);
                name = value;
            }
        }

        public double BasePrice
        {
            get => basePrice;
            private set
            {
                if (value <= 0)
                    throw new InvalidPriceException(value);
                basePrice = value;
            }
        }

        protected TariffBase(string name, double basePrice, IPricingStrategy pricingStrategy)
        {
            Name = name;
            BasePrice = basePrice;
            this.pricingStrategy = pricingStrategy ??
                throw new ArgumentNullException(nameof(pricingStrategy));
        }

        public virtual double GetFinalPrice() => pricingStrategy.CalculatePrice(BasePrice);

        public virtual string GetTariffInfo() =>
            $"{Name}: Базовая цена = {BasePrice:F2} руб., " +
            $"Итоговая цена = {GetFinalPrice():F2} руб., " +
            $"Тип: {pricingStrategy.GetStrategyDescription()}";

        public override string ToString() => GetTariffInfo();
    }

    public class RegularTariff : TariffBase
    {
        public RegularTariff(string name, double basePrice)
            : base(name, basePrice, new RegularPricingStrategy()) { }

        public override string GetTariffInfo() =>
            $"Обычный тариф '{Name}': {BasePrice:F2} руб./мин.";
    }

    public class DiscountTariff : TariffBase
    {
        private readonly double discountPercent;

        public double DiscountPercent => discountPercent;

        public DiscountTariff(string name, double basePrice, double discountPercent)
            : base(name, basePrice, new DiscountPricingStrategy(discountPercent))
        {
            if (discountPercent < 0 || discountPercent > 100)
                throw new ArgumentException("Скидка должна быть от 0 до 100%");

            this.discountPercent = discountPercent;
        }

        public override string GetTariffInfo() =>
            $"Тариф со скидкой '{Name}': Базовая цена = {BasePrice:F2} руб., " +
            $"Скидка = {discountPercent}%, Итоговая цена = {GetFinalPrice():F2} руб./мин.";
    }

    public interface IMinTariffFinder
    {
        ITariff FindMinTariff(IEnumerable<ITariff> tariffs);
    }

    public class MinPriceTariffFinder : IMinTariffFinder
    {
        public ITariff FindMinTariff(IEnumerable<ITariff> tariffs)
        {
            if (tariffs == null || !tariffs.Any())
                throw new InvalidOperationException("Список тарифов пуст");

            return tariffs.OrderBy(t => t.GetFinalPrice()).First();
        }
    }

    public class ShippingCompany
    {
        private readonly List<ITariff> tariffs;
        private readonly IMinTariffFinder minTariffFinder;
        private readonly string companyName;

        public string CompanyName => companyName;
        public IReadOnlyList<ITariff> Tariffs => tariffs.AsReadOnly();

        public ShippingCompany(string name, IMinTariffFinder minTariffFinder = null)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Название компании не может быть пустым");

            companyName = name;
            tariffs = new List<ITariff>();
            this.minTariffFinder = minTariffFinder ?? new MinPriceTariffFinder();
        }

        public void AddTariff(ITariff tariff)
        {
            if (tariff == null)
                throw new ArgumentNullException(nameof(tariff));

            if (tariffs.Any(t => t.Name.Equals(tariff.Name, StringComparison.OrdinalIgnoreCase)))
            {
                Console.WriteLine($"Внимание: Тариф с именем '{tariff.Name}' уже существует!");
                return;
            }

            tariffs.Add(tariff);
            Console.WriteLine($"Тариф '{tariff.Name}' успешно добавлен.");
        }

        public void AddTariff(string name, double basePrice)
        {
            try
            {
                AddTariff(new RegularTariff(name, basePrice));
            }
            catch (TariffException ex)
            {
                Console.WriteLine($"Ошибка при добавлении тарифа: {ex.Message}");
            }
        }

        public void AddTariff(string name, double basePrice, double discountPercent)
        {
            try
            {
                AddTariff(new DiscountTariff(name, basePrice, discountPercent));
            }
            catch (TariffException ex)
            {
                Console.WriteLine($"Ошибка при добавлении тарифа: {ex.Message}");
            }
            catch (ArgumentException ex)
            {
                Console.WriteLine($"Ошибка при добавлении тарифа: {ex.Message}");
            }
        }

        public ITariff FindMinTariff()
        {
            try
            {
                var minTariff = minTariffFinder.FindMinTariff(tariffs);
                Console.WriteLine($"Тариф с минимальной стоимостью: {minTariff.GetTariffInfo()}");
                return minTariff;
            }
            catch (InvalidOperationException ex)
            {
                Console.WriteLine($"Не удалось найти минимальный тариф: {ex.Message}");
                return null;
            }
        }

        public void DisplayAllTariffs()
        {
            if (!tariffs.Any())
            {
                Console.WriteLine("Тарифы отсутствуют.");
                return;
            }

            Console.WriteLine($"\nСписок тарифов компании '{companyName}':");
            Console.WriteLine(new string('-', 60));

            for (int i = 0; i < tariffs.Count; i++)
            {
                Console.WriteLine($"{i + 1}. {tariffs[i].GetTariffInfo()}");
            }

            Console.WriteLine(new string('-', 60));
        }

        public double CalculateAveragePrice()
        {
            if (!tariffs.Any())
                return 0;

            return tariffs.Average(t => t.GetFinalPrice());
        }
    }

    public static class InputValidator
    {
        public static bool TryParseDouble(string input, out double value, string fieldName)
        {
            if (!double.TryParse(input, out value))
            {
                Console.WriteLine($"Ошибка: Неверный формат {fieldName}. Введите число.");
                return false;
            }
            return true;
        }

        public static bool ValidatePrice(double price)
        {
            if (price <= 0)
            {
                Console.WriteLine("Ошибка: Цена должна быть положительной.");
                return false;
            }
            return true;
        }

        public static bool ValidateDiscount(double discount)
        {
            if (discount < 0 || discount > 100)
            {
                Console.WriteLine("Ошибка: Скидка должна быть в диапазоне от 0 до 100%.");
                return false;
            }
            return true;
        }

        public static bool ValidateTariffName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                Console.WriteLine("Ошибка: Название тарифа не может быть пустым.");
                return false;
            }
            return true;
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;

            Console.WriteLine("=== Система управления тарифами компании грузоперевозок ===\n");

            var company = new ShippingCompany("Быстрая доставка");

            try
            {
                company.AddTariff("Эконом", 50.0);
                company.AddTariff("Стандарт", 75.0);
                company.AddTariff("Бизнес", 100.0, 10);
                company.AddTariff("VIP", 120.0, 15);
                company.AddTariff("Спецпредложение", 90.0, 20);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Произошла ошибка при инициализации тарифов: {ex.Message}");
            }

            bool exit = false;

            while (!exit)
            {
                DisplayMenu();

                if (!int.TryParse(Console.ReadLine(), out int choice))
                {
                    Console.WriteLine("Ошибка: Введите число от 0 до 5.");
                    continue;
                }

                switch (choice)
                {
                    case 1:
                        AddRegularTariff(company);
                        break;
                    case 2:
                        AddDiscountTariff(company);
                        break;
                    case 3:
                        company.DisplayAllTariffs();
                        break;
                    case 4:
                        company.FindMinTariff();
                        break;
                    case 5:
                        var averagePrice = company.CalculateAveragePrice();
                        Console.WriteLine($"Средняя стоимость тарифов: {averagePrice:F2} руб./мин.");
                        break;
                    case 0:
                        exit = true;
                        Console.WriteLine("Выход из программы...");
                        break;
                    default:
                        Console.WriteLine("Неверный выбор. Попробуйте снова.");
                        break;
                }

                Console.WriteLine();
            }
        }

        static void DisplayMenu()
        {
            Console.WriteLine("Меню:");
            Console.WriteLine("1. Добавить обычный тариф");
            Console.WriteLine("2. Добавить тариф со скидкой");
            Console.WriteLine("3. Показать все тарифы");
            Console.WriteLine("4. Найти тариф с минимальной стоимостью");
            Console.WriteLine("5. Рассчитать среднюю стоимость тарифов");
            Console.WriteLine("0. Выход");
            Console.Write("Выберите действие: ");
        }

        static void AddRegularTariff(ShippingCompany company)
        {
            Console.Write("Введите название тарифа: ");
            string name = Console.ReadLine();

            if (!InputValidator.ValidateTariffName(name))
                return;

            Console.Write("Введите базовую цену (руб./мин.): ");
            string priceInput = Console.ReadLine();

            if (!InputValidator.TryParseDouble(priceInput, out double price, "цены"))
                return;

            if (!InputValidator.ValidatePrice(price))
                return;

            company.AddTariff(name, price);
        }

        static void AddDiscountTariff(ShippingCompany company)
        {
            Console.Write("Введите название тарифа: ");
            string name = Console.ReadLine();

            if (!InputValidator.ValidateTariffName(name))
                return;

            Console.Write("Введите базовую цену (руб./мин.): ");
            string priceInput = Console.ReadLine();

            if (!InputValidator.TryParseDouble(priceInput, out double price, "цены"))
                return;

            if (!InputValidator.ValidatePrice(price))
                return;

            Console.Write("Введите размер скидки (%): ");
            string discountInput = Console.ReadLine();

            if (!InputValidator.TryParseDouble(discountInput, out double discount, "скидки"))
                return;

            if (!InputValidator.ValidateDiscount(discount))
                return;

            company.AddTariff(name, price, discount);
        }
    }
}