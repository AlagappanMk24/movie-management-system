using BookingService.Application.DTOs;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace BookingService.Infrastructure.Services
{
    public class TicketPdfDocument(TicketPdfModel ticket) : IDocument
    {
        private readonly TicketPdfModel _ticket = ticket;

        private static readonly string PrimaryColor = "#4c1d95";
        private static readonly string AccentColor = "#0f766e";
        private static readonly string TextDark = "#111827";
        private static readonly string TextLight = "#6b7280";
        private static readonly string BorderColor = "#e5e7eb";

        public DocumentMetadata GetMetadata() => DocumentMetadata.Default;

        public void Compose(IDocumentContainer container)
        {
            container.Page(page =>
            {
                page.Size(PageSizes.A4);
                page.Margin(40);
                page.PageColor("#f3f4f6");
                page.DefaultTextStyle(x => x.FontSize(11).FontFamily(Fonts.Lato));

                page.Content()
                    .AlignCenter()
                    .PaddingVertical(20)
                    .Column(column =>
                    {
                        column.Item().Width(500).Element(ComposeTicketCard);
                    });

                page.Footer()
                    .AlignCenter()
                    .Text(x =>
                    {
                        x.Span("Thank you for choosing ").FontColor(TextLight);
                        x.Span("Movie Master").FontColor(PrimaryColor).SemiBold();
                        x.Span(". This is an automated message.").FontColor(TextLight);
                    });
            });
        }

        private void ComposeTicketCard(IContainer container)
        {
            container
                .Background(Colors.White)
                .Border(1)
                .BorderColor(BorderColor)
                .CornerRadius(12)
                .Column(column =>
                {
                    column.Item().Element(ComposeHeader);
                    column.Item().Padding(30).Element(ComposeBody);
                    column.Item().LineHorizontal(1).LineColor(BorderColor);
                    column.Item().Padding(30).Element(ComposeFooter);
                });
        }

        private void ComposeHeader(IContainer container)
        {
            container
                .Background(PrimaryColor)
                .Padding(30)
                .Row(row =>
                {
                    if (_ticket.MoviePoster != null && _ticket.MoviePoster.Length > 0)
                    {
                        row.AutoItem()
                            .Width(100)
                            .Height(140)
                            .Border(2)
                            .BorderColor(Colors.White)
                            .Image(_ticket.MoviePoster, ImageScaling.FitArea);
                    }

                    row.RelativeItem()
                        .PaddingLeft(20)
                        .AlignMiddle()
                        .Column(column =>
                        {
                            column.Item().Text("MOVIE TICKET")
                                .FontSize(10)
                                .SemiBold()
                                .LetterSpacing(0.1f)
                                .FontColor("#c4b5fd");

                            column.Item().PaddingTop(5).Text(_ticket.MovieName)
                                .FontSize(24)
                                .Bold()
                                .FontColor(Colors.White);

                            column.Item().PaddingTop(8).Text(_ticket.TheatreName)
                                .FontSize(14)
                                .FontColor("#e9d5ff");

                            column.Item().PaddingTop(3).Text(_ticket.Screen)
                                .FontSize(12)
                                .FontColor("#e9d5ff");
                        });
                });
        }
        private void ComposeBody(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().Row(row =>
                {
                    row.RelativeItem().Component(
                        new LabelValueComponent("Date", _ticket.ShowDate.ToString("dd MMM yyyy")));

                    row.RelativeItem().Component(
                        new LabelValueComponent("Time", _ticket.ShowTime));

                    row.RelativeItem().Component(
                        new LabelValueComponent("Total Seats", _ticket.SeatCount.ToString()));
                });

                column.Item().PaddingTop(20).Component(
                    new LabelValueComponent("Address", _ticket.Address));

                column.Item().PaddingTop(20).Element(ComposeSeats);
            });
        }

        private void ComposeSeats(IContainer container)
        {
            container.Column(column =>
            {
                column.Item().Text("Your Seats")
                    .FontSize(10)
                    .FontColor(TextLight)
                    .SemiBold();

                var sortedSeats = SeatSorter.SortSeats(_ticket.SeatNos ?? []);

                // Use Grid to arrange seats in rows and columns
                column.Item().PaddingTop(5).Grid(grid =>
                {
                    // Set how many seats per row you want (e.g., 5 seats per row)
                    grid.Columns(5);

                    foreach (var seat in sortedSeats)
                    {
                        grid.Item()
                            .Padding(2) // Spacing between grid items
                            .Background("#ccfbf1")
                            .CornerRadius(4)
                            .PaddingVertical(4)
                            .PaddingHorizontal(8)
                            .Text(seat)
                            .FontSize(13)
                            .SemiBold()
                            .FontColor(AccentColor);
                    }
                });
            });
        }
        private void ComposeFooter(IContainer container)
        {
            container.Row(row =>
            {
                row.RelativeItem().Column(column =>
                {
                    column.Item().Text("Total Amount")
                        .FontSize(11)
                        .FontColor(TextLight);

                    column.Item().PaddingTop(2).Text($"₹{_ticket.Amount}")
                        .FontSize(24)
                        .Bold()
                        .FontColor(PrimaryColor);
                });

                if (_ticket.QrCodeImage != null && _ticket.QrCodeImage.Length > 0)
                {
                    row.AutoItem()
                        .AlignRight()
                        .AlignBottom()
                        .Width(100)
                        .Height(100)
                        .Image(_ticket.QrCodeImage, ImageScaling.FitArea);
                }
            });
        }

        private class LabelValueComponent(string label, string value) : IComponent
        {
            private readonly string _label = label;
            private readonly string _value = value;

            public void Compose(IContainer container)
            {
                container.Column(column =>
                {
                    column.Item().Text(_label)
                        .FontSize(10)
                        .FontColor(TextLight);

                    column.Item().PaddingTop(2).Text(_value)
                        .FontSize(13)
                        .SemiBold()
                        .FontColor(TextDark);
                });
            }
        }
    }
}