# RestaurantBotPOC API

A containerized C# Web API backend service built using Clean Architecture principles, utilizing Entity Framework Core, PostgreSQL (hosted on Supabase), and Serilog. Contains a complete AI Bot ordering integration pipeline and an automated Python test suite.

## 🚀 Features
* **Authentication**: JWT Bearer token authentication with role-based authorization (Admin/Owner/Customer).
* **Restaurant & Menu Management**: Full CRUD support for restaurants, menu categories, spice levels, add-on options, and menu items with business rule validations.
* **Shopping Cart**: Real-time customer shopping carts.
* **Orders & Checkout**: Automated mock payment processing, order lifecycle handling, and owner/customer dashboard metrics.
* **Bot APIs**: Tailored lightweight REST endpoints for AI/Voice integration with API key security (`X-Bot-API-Key`).
* **Clean Architecture**: Decoupled layers spanning Domain, Application, Contracts, Infrastructure, and Persistence.

---

## 🛠️ Local Development Setup

### Prerequisite: Database Connection
Update the `DefaultConnection` connection string in `src/RestaurantBotPOC.Api/appsettings.Development.json` with your Supabase PostgreSQL credentials.

### Run the Application
From the root workspace folder, compile and run the project:
```bash
dotnet run --project src/RestaurantBotPOC.Api/RestaurantBotPOC.Api.csproj --launch-profile http
```

The API will start listening at:
* **Base URL**: `http://localhost:5041`
* **Swagger UI**: `http://localhost:5041/swagger`
* **Health Endpoint**: `http://localhost:5041/health`

---

## 🧪 Integration Testing
The project includes a modular Python-based integration testing suite checking all business logic flows.

### Run All Tests
```bash
python Tests/run_all_tests.py
```

This will run all 57 endpoints and business-rule validation checks:
* `test_auth.py`
* `test_restaurant.py`
* `test_menu.py`
* `test_customer_cart.py`
* `test_orders.py`
* `test_dashboard.py`
* `test_bot_integration.py`

---

## ☁️ Deployment (Google Cloud Run)
The application is pre-configured for automated CI/CD deployment to **Google Cloud Run** using GitHub Actions:
* **Configuration**: Dockerfile located in the root workspace.
* **Pipeline**: Workflow file located at `.github/workflows/deploy.yml`.
