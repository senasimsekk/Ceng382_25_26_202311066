using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PandaEats.Backend.Data;
using PandaEats.Backend.Models;
using PandaEats.Backend.Services;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace PandaEats.Backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly AppDbContext db;
        private readonly IEmailService emailService;

        public OrdersController(AppDbContext db, IEmailService emailService)
        {
            this.db = db;
            this.emailService = emailService;
        }

        // POST: api/Orders
        [HttpPost]
        public async Task<IActionResult> CreateOrder(CreateOrderRequest request)
        {
            if (request == null)
            {
                return BadRequest("Order request is empty.");
            }

            if (request.UserId <= 0)
            {
                return BadRequest("User id is required.");
            }

            if (request.CatererId <= 0)
            {
                return BadRequest("Caterer id is required.");
            }

            if (request.Items == null || request.Items.Count == 0)
            {
                return BadRequest("Order must contain at least one item.");
            }

            var user = await db.Users
                .Include(u => u.Role)
                .FirstOrDefaultAsync(u => u.Id == request.UserId);

            if (user == null)
            {
                return BadRequest("User not found.");
            }

            var caterer = await db.Caterers
                .Include(c => c.User)
                .FirstOrDefaultAsync(c => c.Id == request.CatererId);

            if (caterer == null)
            {
                return BadRequest("Caterer not found.");
            }

            if (caterer.IsBlocked)
            {
                return BadRequest("This caterer is blocked.");
            }

            if (!caterer.IsApproved)
            {
                return BadRequest("This caterer is not approved yet.");
            }

            decimal totalPrice = 0;

            var order = new Order
            {
                UserId = request.UserId,
                CatererId = request.CatererId,
                OrderDate = DateTime.Now,
                Status = "Pending",
                TotalPrice = 0,
                OrderItems = new List<OrderItem>()
            };

            foreach (var item in request.Items)
            {
                var menuItem = await db.MenuItems
                    .FirstOrDefaultAsync(m => m.Id == item.MenuItemId);

                if (menuItem == null)
                {
                    return BadRequest("Menu item not found. Id: " + item.MenuItemId);
                }

                if (menuItem.CatererId != request.CatererId)
                {
                    return BadRequest("All items must belong to the selected caterer.");
                }

                if (item.Quantity <= 0)
                {
                    return BadRequest("Quantity must be greater than zero.");
                }

                var unitPrice = item.UnitPrice > 0 ? item.UnitPrice : menuItem.Price;
                var lineTotal = unitPrice * item.Quantity;

                totalPrice += lineTotal;

                var orderItem = new OrderItem
                {
                    MenuItemId = item.MenuItemId,
                    Quantity = item.Quantity,
                    UnitPrice = unitPrice,
                    SelectedOptionsText = item.SelectedOptionsText ?? ""
                };

                order.OrderItems.Add(orderItem);
            }

            order.TotalPrice = totalPrice;

            db.Orders.Add(order);

            db.SystemLogs.Add(new SystemLog
            {
                LogType = "ORDER_CREATED",
                Level = "Success",
                Message = "Order created for user: " + user.Email,
                UserEmail = user.Email
            });

            db.SystemLogs.Add(new SystemLog
            {
                LogType = "PAYMENT_SIMULATED",
                Level = "Success",
                Message = "Payment simulation completed for order.",
                UserEmail = user.Email
            });

            await db.SaveChangesAsync();

            await SendOrderEmails(order.Id);

            return Ok(new
            {
                Message = "Order created successfully.",
                OrderId = order.Id,
                TotalPrice = order.TotalPrice,
                Status = order.Status
            });
        }

        // GET: api/Orders/user/1
        [HttpGet("user/{userId}")]
        public async Task<IActionResult> GetUserOrders(int userId)
        {
            var orders = await db.Orders
                .Include(o => o.Caterer)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new
                {
                    o.Id,
                    o.UserId,
                    o.CatererId,
                    RestaurantName = o.Caterer != null ? o.Caterer.RestaurantName : "",
                    o.TotalPrice,
                    o.OrderDate,
                    o.Status,
                    Items = o.OrderItems.Select(oi => new
                    {
                        oi.Id,
                        oi.MenuItemId,
                        MenuItemTitle = oi.MenuItem != null ? oi.MenuItem.Title : "",
                        oi.Quantity,
                        oi.UnitPrice,
                        oi.SelectedOptionsText
                    }).ToList()
                })
                .ToListAsync();

            return Ok(orders);
        }

        // GET: api/Orders/caterer/1
        [HttpGet("caterer/{catererId}")]
        public async Task<IActionResult> GetCatererOrders(int catererId)
        {
            var orders = await db.Orders
                .Include(o => o.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .Where(o => o.CatererId == catererId)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new
                {
                    o.Id,
                    o.UserId,
                    CustomerName = o.User != null ? o.User.FirstName + " " + o.User.LastName : "",
                    CustomerEmail = o.User != null ? o.User.Email : "",
                    o.CatererId,
                    o.TotalPrice,
                    o.OrderDate,
                    o.Status,
                    Items = o.OrderItems.Select(oi => new
                    {
                        oi.Id,
                        oi.MenuItemId,
                        MenuItemTitle = oi.MenuItem != null ? oi.MenuItem.Title : "",
                        oi.Quantity,
                        oi.UnitPrice,
                        oi.SelectedOptionsText
                    }).ToList()
                })
                .ToListAsync();

            return Ok(orders);
        }

        // GET: api/Orders
        [HttpGet]
        public async Task<IActionResult> GetAllOrders()
        {
            var orders = await db.Orders
                .Include(o => o.User)
                .Include(o => o.Caterer)
                .OrderByDescending(o => o.OrderDate)
                .Select(o => new
                {
                    o.Id,
                    CustomerName = o.User != null ? o.User.FirstName + " " + o.User.LastName : "",
                    CustomerEmail = o.User != null ? o.User.Email : "",
                    RestaurantName = o.Caterer != null ? o.Caterer.RestaurantName : "",
                    o.TotalPrice,
                    o.OrderDate,
                    o.Status
                })
                .ToListAsync();

            return Ok(orders);
        }

        // GET: api/Orders/1
        [HttpGet("{orderId}")]
        public async Task<IActionResult> GetOrderById(int orderId)
        {
            var order = await db.Orders
                .Include(o => o.User)
                .Include(o => o.Caterer)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound("Order not found.");
            }

            var result = new
            {
                order.Id,
                order.UserId,
                CustomerName = order.User != null ? order.User.FirstName + " " + order.User.LastName : "",
                CustomerEmail = order.User != null ? order.User.Email : "",
                order.CatererId,
                RestaurantName = order.Caterer != null ? order.Caterer.RestaurantName : "",
                RestaurantAddress = order.Caterer != null ? order.Caterer.RestaurantAddress : "",
                BusinessPhone = order.Caterer != null ? order.Caterer.BusinessPhone : "",
                order.TotalPrice,
                order.OrderDate,
                order.Status,
                Items = order.OrderItems.Select(oi => new
                {
                    oi.Id,
                    oi.MenuItemId,
                    MenuItemTitle = oi.MenuItem != null ? oi.MenuItem.Title : "",
                    oi.Quantity,
                    oi.UnitPrice,
                    oi.SelectedOptionsText
                }).ToList()
            };

            return Ok(result);
        }

        // PUT: api/Orders/1/status
        [HttpPut("{orderId}/status")]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, UpdateOrderStatusRequest request)
        {
            var order = await db.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound("Order not found.");
            }

            if (string.IsNullOrWhiteSpace(request.Status))
            {
                return BadRequest("Status is required.");
            }

            order.Status = request.Status;

            db.SystemLogs.Add(new SystemLog
            {
                LogType = "ORDER_STATUS_UPDATED",
                Level = "Success",
                Message = "Order #" + order.Id + " status changed to " + order.Status,
                UserEmail = order.User != null ? order.User.Email : ""
            });

            await db.SaveChangesAsync();

            return Ok(new
            {
                Message = "Order status updated successfully.",
                OrderId = order.Id,
                Status = order.Status
            });
        }
        // GET: api/Orders/1/receipt-pdf
[HttpGet("{orderId}/receipt-pdf")]
public async Task<IActionResult> GetReceiptPdf(int orderId)
{
    var order = await db.Orders
        .Include(o => o.User)
        .Include(o => o.Caterer)
        .Include(o => o.OrderItems)
        .ThenInclude(oi => oi.MenuItem)
        .FirstOrDefaultAsync(o => o.Id == orderId);

    if (order == null)
    {
        return NotFound("Order not found.");
    }

    var customerName = order.User != null
        ? order.User.FirstName + " " + order.User.LastName
        : "-";

    var customerEmail = order.User != null
        ? order.User.Email
        : "-";

    var restaurantName = order.Caterer != null
        ? order.Caterer.RestaurantName
        : "-";

    var restaurantAddress = order.Caterer != null
        ? order.Caterer.RestaurantAddress
        : "-";

    var pdfBytes = Document.Create(container =>
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(40);
            page.DefaultTextStyle(x => x.FontSize(11));

            page.Header()
                .Column(column =>
                {
                    column.Item().Text("PandaBites Receipt")
                        .FontSize(24)
                        .Bold();

                    column.Item().Text("Asian Catering Order Receipt")
                        .FontSize(12)
                        .FontColor(Colors.Grey.Darken1);

                    column.Item().PaddingTop(10).LineHorizontal(1);
                });

            page.Content()
                .PaddingVertical(20)
                .Column(column =>
                {
                    column.Spacing(12);

                    column.Item().Text("Receipt Information")
                        .FontSize(16)
                        .Bold();

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn();
                            columns.RelativeColumn();
                        });

                        AddInfoRow(table, "Order ID", order.Id.ToString());
                        AddInfoRow(table, "Customer", customerName);
                        AddInfoRow(table, "Customer Email", customerEmail);
                        AddInfoRow(table, "Restaurant", restaurantName);
                        AddInfoRow(table, "Restaurant Address", restaurantAddress);
                        AddInfoRow(table, "Purchase Time", order.OrderDate.ToString("dd.MM.yyyy HH:mm"));
                        AddInfoRow(table, "Order Status", order.Status);
                        AddInfoRow(table, "Total Price", order.TotalPrice.ToString("0.00") + " TL");
                    });

                    column.Item().PaddingTop(8).Text("Ordered Items")
                        .FontSize(16)
                        .Bold();

                    column.Item().Table(table =>
                    {
                        table.ColumnsDefinition(columns =>
                        {
                            columns.RelativeColumn(3);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                            columns.RelativeColumn(1);
                        });

                        table.Header(header =>
                        {
                            header.Cell().Element(CellHeader).Text("Item");
                            header.Cell().Element(CellHeader).Text("Qty");
                            header.Cell().Element(CellHeader).Text("Unit");
                            header.Cell().Element(CellHeader).Text("Total");
                        });

                        foreach (var item in order.OrderItems)
                        {
                            var itemName = item.MenuItem != null ? item.MenuItem.Title : "-";
                            var lineTotal = item.Quantity * item.UnitPrice;

                            table.Cell().Element(CellBody).Text(itemName);
                            table.Cell().Element(CellBody).Text(item.Quantity.ToString());
                            table.Cell().Element(CellBody).Text(item.UnitPrice.ToString("0.00") + " TL");
                            table.Cell().Element(CellBody).Text(lineTotal.ToString("0.00") + " TL");
                        }
                    });

                    column.Item().PaddingTop(12).Text("Payment Summary")
                        .FontSize(16)
                        .Bold();

                    column.Item().Text(
                        "Payment was completed using the PandaBites demo payment screen. " +
                        "Card information is not stored in the system."
                    );
                });

            page.Footer()
                .AlignCenter()
                .Text(text =>
                {
                    text.Span("Generated by PandaBites - ");
                    text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                });
        });
    }).GeneratePdf();

    return File(
        pdfBytes,
        "application/pdf",
        "PandaBites_Receipt_Order_" + order.Id + ".pdf"
    );
}

        // GET: api/Orders/1/agreement-pdf
        [HttpGet("{orderId}/agreement-pdf")]
        public async Task<IActionResult> GetAgreementPdf(int orderId)
        {
            var order = await db.Orders
                .Include(o => o.User)
                .Include(o => o.Caterer)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return NotFound("Order not found.");
            }

            var customerName = order.User != null
                ? order.User.FirstName + " " + order.User.LastName
                : "-";

            var customerEmail = order.User != null
                ? order.User.Email
                : "-";

            var restaurantName = order.Caterer != null
                ? order.Caterer.RestaurantName
                : "-";

            var restaurantAddress = order.Caterer != null
                ? order.Caterer.RestaurantAddress
                : "-";

            var pdfBytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(40);
                    page.DefaultTextStyle(x => x.FontSize(11));

                    page.Header()
                        .Column(column =>
                        {
                            column.Item().Text("PandaBites Purchase Agreement")
                                .FontSize(22)
                                .Bold();

                            column.Item().Text("Order Agreement and Customer Confirmation")
                                .FontSize(12)
                                .FontColor(Colors.Grey.Darken1);

                            column.Item().PaddingTop(10).LineHorizontal(1);
                        });

                    page.Content()
                        .PaddingVertical(20)
                        .Column(column =>
                        {
                            column.Spacing(12);

                            column.Item().Text("Agreement Summary")
                                .FontSize(16)
                                .Bold();

                            column.Item().Text(
                                "This agreement confirms that the customer has placed an order through the PandaBites platform. " +
                                "The customer agrees to pay the displayed total price, and the caterer agrees to prepare the listed items according to the order details."
                            );

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn();
                                    columns.RelativeColumn();
                                });

                                AddInfoRow(table, "Order ID", order.Id.ToString());
                                AddInfoRow(table, "Customer", customerName);
                                AddInfoRow(table, "Customer Email", customerEmail);
                                AddInfoRow(table, "Restaurant", restaurantName);
                                AddInfoRow(table, "Restaurant Address", restaurantAddress);
                                AddInfoRow(table, "Purchase Time", order.OrderDate.ToString("dd.MM.yyyy HH:mm"));
                                AddInfoRow(table, "Order Status", order.Status);
                                AddInfoRow(table, "Total Price", "$" + order.TotalPrice.ToString("0.00"));
                            });

                            column.Item().PaddingTop(8).Text("Ordered Items")
                                .FontSize(16)
                                .Bold();

                            column.Item().Table(table =>
                            {
                                table.ColumnsDefinition(columns =>
                                {
                                    columns.RelativeColumn(3);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                    columns.RelativeColumn(1);
                                });

                                table.Header(header =>
                                {
                                    header.Cell().Element(CellHeader).Text("Item");
                                    header.Cell().Element(CellHeader).Text("Qty");
                                    header.Cell().Element(CellHeader).Text("Unit");
                                    header.Cell().Element(CellHeader).Text("Total");
                                });

                                foreach (var item in order.OrderItems)
                                {
                                    var itemName = item.MenuItem != null ? item.MenuItem.Title : "-";
                                    var lineTotal = item.Quantity * item.UnitPrice;

                                    table.Cell().Element(CellBody).Text(itemName);
                                    table.Cell().Element(CellBody).Text(item.Quantity.ToString());
                                    table.Cell().Element(CellBody).Text("$" + item.UnitPrice.ToString("0.00"));
                                    table.Cell().Element(CellBody).Text("$" + lineTotal.ToString("0.00"));
                                }
                            });

                            column.Item().PaddingTop(12).Text("Agreement Terms")
                                .FontSize(16)
                                .Bold();

                            column.Item().Text(
                                "1. The customer confirms that the order information is correct.\n" +
                                "2. The caterer is responsible for preparing the ordered food items.\n" +
                                "3. PandaBites keeps the order record for tracking and support purposes.\n" +
                                "4. Payment card information is not stored by PandaBites in this demo system.\n" +
                                "5. This agreement is automatically generated after a successful purchase."
                            );

                            column.Item().PaddingTop(18).Row(row =>
                            {
                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("Customer Confirmation").Bold();
                                    c.Item().PaddingTop(25).LineHorizontal(1);
                                    c.Item().Text(customerName).FontSize(10);
                                });

                                row.ConstantItem(40);

                                row.RelativeItem().Column(c =>
                                {
                                    c.Item().Text("Caterer Confirmation").Bold();
                                    c.Item().PaddingTop(25).LineHorizontal(1);
                                    c.Item().Text(restaurantName).FontSize(10);
                                });
                            });
                        });

                    page.Footer()
                        .AlignCenter()
                        .Text(text =>
                        {
                            text.Span("Generated by PandaBites - ");
                            text.Span(DateTime.Now.ToString("dd.MM.yyyy HH:mm"));
                        });
                });
            }).GeneratePdf();

            db.SystemLogs.Add(new SystemLog
            {
                LogType = "AGREEMENT_PDF_GENERATED",
                Level = "Success",
                Message = "Agreement PDF generated for order #" + order.Id,
                UserEmail = order.User != null ? order.User.Email : ""
            });

            await db.SaveChangesAsync();

            return File(
                pdfBytes,
                "application/pdf",
                "PandaBites_Agreement_Order_" + order.Id + ".pdf"
            );
        }

        private async Task SendOrderEmails(int orderId)
        {
            var order = await db.Orders
                .Include(o => o.User)
                .Include(o => o.Caterer)
                .ThenInclude(c => c.User)
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.MenuItem)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
            {
                return;
            }

            if (order.User == null)
            {
                return;
            }

            if (order.Caterer == null)
            {
                return;
            }

            var itemRows = "";

            foreach (var orderItem in order.OrderItems)
            {
                var itemName = orderItem.MenuItem != null ? orderItem.MenuItem.Title : "-";

                itemRows += $@"
                    <tr>
                        <td>{itemName}</td>
                        <td>{orderItem.Quantity}</td>
                        <td>${orderItem.UnitPrice:0.00}</td>
                        <td>{orderItem.SelectedOptionsText}</td>
                    </tr>
                ";
            }

            var userEmailBody = $@"
                <h2>🐼 PandaBites Order Confirmation</h2>
                <p>Hello {order.User.FirstName},</p>
                <p>Your order has been received successfully.</p>

                <h3>Order Details</h3>
                <p>
                    <strong>Order ID:</strong> {order.Id}<br/>
                    <strong>Customer:</strong> {order.User.FirstName} {order.User.LastName}<br/>
                    <strong>Restaurant:</strong> {order.Caterer.RestaurantName}<br/>
                    <strong>Purchase Time:</strong> {order.OrderDate}<br/>
                    <strong>Status:</strong> {order.Status}<br/>
                    <strong>Total Price:</strong> ${order.TotalPrice:0.00}
                </p>

                <h3>Ordered Items</h3>
                <table border='1' cellpadding='6' cellspacing='0'>
                    <tr>
                        <th>Item</th>
                        <th>Quantity</th>
                        <th>Unit Price</th>
                        <th>Options</th>
                    </tr>
                    {itemRows}
                </table>

                <p>Thank you for using PandaBites.</p>
            ";

            var catererEmailBody = $@"
                <h2>🐼 New PandaBites Order</h2>
                <p>Hello {order.Caterer.RestaurantName},</p>
                <p>You have received a new order.</p>

                <h3>Order Details</h3>
                <p>
                    <strong>Order ID:</strong> {order.Id}<br/>
                    <strong>Customer:</strong> {order.User.FirstName} {order.User.LastName}<br/>
                    <strong>Customer Email:</strong> {order.User.Email}<br/>
                    <strong>Purchase Time:</strong> {order.OrderDate}<br/>
                    <strong>Status:</strong> {order.Status}<br/>
                    <strong>Total Price:</strong> ${order.TotalPrice:0.00}
                </p>

                <h3>Ordered Items</h3>
                <table border='1' cellpadding='6' cellspacing='0'>
                    <tr>
                        <th>Item</th>
                        <th>Quantity</th>
                        <th>Unit Price</th>
                        <th>Options</th>
                    </tr>
                    {itemRows}
                </table>
            ";

            try
            {
                await emailService.SendEmailAsync(
                    order.User.Email,
                    "Your PandaBites order has been confirmed",
                    userEmailBody
                );

                if (order.Caterer.User != null &&
                    !string.IsNullOrWhiteSpace(order.Caterer.User.Email))
                {
                    await emailService.SendEmailAsync(
                        order.Caterer.User.Email,
                        "New order received on PandaBites",
                        catererEmailBody
                    );
                }

                db.SystemLogs.Add(new SystemLog
                {
                    LogType = "EMAIL_SENT",
                    Level = "Success",
                    Message = "Order confirmation emails sent for order #" + order.Id,
                    UserEmail = order.User.Email
                });

                await db.SaveChangesAsync();
            }
            catch
            {
                db.SystemLogs.Add(new SystemLog
                {
                    LogType = "EMAIL_FAILED",
                    Level = "Error",
                    Message = "Order was created but email could not be sent. Order #" + order.Id,
                    UserEmail = order.User.Email
                });

                await db.SaveChangesAsync();
            }
        }

        private static IContainer CellHeader(IContainer container)
        {
            return container
                .Background(Colors.Grey.Lighten3)
                .Border(1)
                .BorderColor(Colors.Grey.Lighten1)
                .Padding(6);
        }

        private static IContainer CellBody(IContainer container)
        {
            return container
                .BorderBottom(1)
                .BorderColor(Colors.Grey.Lighten2)
                .Padding(6);
        }

        private static void AddInfoRow(TableDescriptor table, string label, string value)
        {
            table.Cell().Element(CellBody).Text(label).Bold();
            table.Cell().Element(CellBody).Text(value);
        }
    }

    public class CreateOrderRequest
    {
        public int UserId { get; set; }

        public int CatererId { get; set; }

        public List<CreateOrderItemRequest> Items { get; set; } = new List<CreateOrderItemRequest>();
    }

    public class CreateOrderItemRequest
    {
        public int MenuItemId { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string SelectedOptionsText { get; set; } = string.Empty;
    }

    public class UpdateOrderStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }
}