using Microsoft.EntityFrameworkCore;
using RestAPI.Models;
using RestAPI.Models.Data;
using RestAPI.Models.Services;

namespace Npp
{
    public class EnterpriseData
    {
        private readonly DbContextOptions<FirstDbContext> options;

        public EnterpriseData()
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Npp22Lab1");
            Directory.CreateDirectory(folder);
            var connection = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(folder, "enterprise.db"),
                ForeignKeys = true
            };
            options = new DbContextOptionsBuilder<FirstDbContext>().UseSqlite(connection.ToString()).Options;
        }

        public async Task Initialize()
        {
            using var db = new FirstDbContext(options);
            await Bootstrap.Initialize(db);
        }

        public async Task<Overview> Read(Filter filter)
        {
            using var db = new FirstDbContext(options);
            var reports = new ReportsService(new EmployeesService(db), new ContractsService(db));
            return await reports.Get(filter);
        }

        public Task Save(object item, bool add)
        {
            using var db = new FirstDbContext(options);
            bool saved;
            switch (item)
            {
                case Employee e:
                    var employees = new EmployeesService(db);
                    saved = add ? employees.Create(e) : employees.Update(e.Id, e);
                    break;
                case Contract c:
                    var contracts = new ContractsService(db);
                    saved = add ? contracts.Create(c) : contracts.Update(c.Number, c);
                    break;
                case Organization o:
                    o.Delivery = null;
                    var organizations = new OrganizationsService(db);
                    saved = add ? organizations.Create(o) : organizations.Update((o.Number, o.SiteId), o);
                    break;
                default:
                    throw new ArgumentException("Неизвестная запись.");
            }
            if (!saved) throw new InvalidOperationException("Обновите данные и повторите сохранение.");
            return Task.CompletedTask;
        }

        public void Delete(object item)
        {
            using var db = new FirstDbContext(options);
            bool deleted = item switch
            {
                Employee e => new EmployeesService(db).Delete(e.Id),
                Contract c => new ContractsService(db).Delete(c.Number),
                Organization o => new OrganizationsService(db).Delete((o.Number, o.SiteId)),
                _ => false
            };
            if (!deleted) throw new InvalidOperationException("Запись не найдена.");
        }

        public async Task<string> Import(string[] files)
        {
            using var db = new FirstDbContext(options);
            var importer = new ImportService(db);
            foreach (var file in files)
            {
                using var input = File.OpenRead(file);
                importer.Read(Path.GetFileName(file), input);
            }
            return await importer.Apply();
        }

        public async Task Export(string format, int table, int report, Filter filter, string path)
        {
            var data = await Read(filter);
            var sheets = ReportsService.Data(data, filter.Country);
            var all = sheets.Concat(data.Reports).ToList();
            byte[] bytes = format switch
            {
                "csv" => ExportService.Csv(all[table - 1]),
                "json" => ExportService.Json(sheets),
                "xml" => ExportService.Xml(sheets),
                "xlsx" => ExportService.Excel(all),
                "pdf" => ExportService.Pdf(data, report - 1),
                _ => throw new ArgumentException("Неизвестный формат.")
            };
            await File.WriteAllBytesAsync(path, bytes);
        }
    }
}
