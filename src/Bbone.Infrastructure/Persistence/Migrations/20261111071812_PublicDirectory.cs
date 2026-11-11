using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Bbone.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PublicDirectory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "DirectoryClinics",
                columns: table => new
                {
                    Slug = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Name = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Address = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Area = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Phone = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DirectoryClinics", x => x.Slug);
                });

            migrationBuilder.CreateTable(
                name: "DirectoryProducts",
                columns: table => new
                {
                    Slug = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Name = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Brand = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    BodyArea = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SourceUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DirectoryProducts", x => x.Slug);
                });

            migrationBuilder.CreateTable(
                name: "DirectoryProductSizes",
                columns: table => new
                {
                    ProductSlug = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Size = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Sku = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    SourceUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    DisplayOrder = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DirectoryProductSizes", x => new { x.ProductSlug, x.Size });
                    table.ForeignKey(
                        name: "FK_DirectoryProductSizes_DirectoryProducts_ProductSlug",
                        column: x => x.ProductSlug,
                        principalTable: "DirectoryProducts",
                        principalColumn: "Slug",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "DirectoryProducts",
                columns: new[] { "Slug", "Name", "Brand", "BodyArea", "SourceUrl", "DisplayOrder" },
                values: new object[,]
                {
                    { "futuro-09039enr", "Băng đầu gối điều chỉnh FUTURO 09039ENR", "FUTURO · 3M", "Đầu gối", "https://www.3m.com.vn/3M/vi_VN/p/d/v100507095/", 1 },
                    { "futuro-46378enr", "Đai cổ tay điều chỉnh FUTURO 46378ENR", "FUTURO · 3M", "Cổ tay", "https://www.3m.com.vn/3M/vi_VN/p/d/v100558157/", 2 },
                    { "futuro-comfort-knee", "Băng đầu gối FUTURO Comfort", "FUTURO · 3M", "Đầu gối", "https://www.3m.com.vn/3M/vi_VN/p/d/v100549002/", 3 },
                    { "futuro-46820enr", "Đai lưng điều chỉnh FUTURO 46820ENR", "FUTURO · 3M", "Lưng", "https://www.3m.com.vn/3M/vi_VN/p/d/v100558159/", 4 },
                    { "futuro-76577enr", "Băng khuỷu tay cỡ S FUTURO 76577ENR", "FUTURO · 3M", "Khuỷu tay", "https://www.3m.com.vn/3M/vi_VN/p/d/v100568360/", 5 },
                    { "futuro-comfort-ankle", "Băng cổ chân FUTURO Comfort", "FUTURO · 3M", "Cổ chân", "https://www.3m.com.vn/3M/vi_VN/p/d/v100568359/", 6 },
                });

            migrationBuilder.InsertData(
                table: "DirectoryProductSizes",
                columns: new[] { "ProductSlug", "Size", "Sku", "SourceUrl", "DisplayOrder" },
                values: new object[,]
                {
                    { "futuro-comfort-knee", "S", "76586ENR", "https://www.3m.com.vn/3M/vi_VN/p/d/v100568358/", 1 },
                    { "futuro-comfort-knee", "M", "76587ENR", "https://www.3m.com.vn/3M/vi_VN/p/d/v100549002/", 2 },
                    { "futuro-comfort-ankle", "S", "76581ENR", "https://www.3m.com.vn/3M/vi_VN/p/d/v100568359/", 1 },
                    { "futuro-comfort-ankle", "M", "76582ENR", "https://www.3m.com.vn/3M/vi_VN/p/d/v100549003/", 2 },
                    { "futuro-comfort-ankle", "L", "76583ENR", "https://www.3m.com.vn/3M/vi_VN/p/d/v100549004/", 3 },
                });

            migrationBuilder.InsertData(
                table: "DirectoryClinics",
                columns: new[] { "Slug", "Name", "Address", "Area", "Phone", "SourceUrl", "DisplayOrder" },
                values: new object[,]
                {
                    { "tam-anh-tphcm", "Bệnh viện Đa khoa Tâm Anh TP.HCM", "2B Phổ Quang, phường Tân Sơn Hòa, TP.HCM", "TP.HCM", "02871026789", "https://tamanhhospital.vn/dich-vu-y-te/kham-dieu-tri-benh-ly-co-xuong-khop/", 1 },
                    { "vinmec-central-park", "Bệnh viện Đa khoa Quốc tế Vinmec Central Park", "720A Điện Biên Phủ, phường Thạnh Mỹ Tây, TP.HCM", "TP.HCM", "02836221166", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-quoc-te-vinmec-central-park-1", 2 },
                    { "dai-hoc-y-duoc-tphcm", "Bệnh viện Đại học Y Dược TP.HCM", "215 Hồng Bàng, phường Chợ Lớn, TP.HCM", "TP.HCM", null, "https://bvdaihoc.com.vn/chuyen-gia-y-te", 3 },
                    { "vinmec-grand-park", "Phòng khám Đa khoa Quốc tế Vinmec Grand Park", "L2-15, Vincom Mega Mall Grand Park, 8 Phước Thiện, phường Long Bình, TP.HCM", "TP.HCM", "02836221166", "https://www.vinmec.com/vie/co-so-y-te/phong-kham-da-khoa-quoc-te-vinmec-grand-park", 4 },
                    { "vinmec-times-city", "Bệnh viện Đa khoa Quốc tế Vinmec Times City", "458 Minh Khai, phường Vĩnh Tuy, Hà Nội", "Hà Nội", "02439743556", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-quoc-te-vinmec-times-city-17265-vi-hoi-suc-cap-cuu", 5 },
                    { "vinmec-smart-city", "Bệnh viện Đa khoa Quốc tế Vinmec Smart City", "2A Tây Mỗ, phường Tây Mỗ, Hà Nội", "Hà Nội", "02432085678", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-vinmec-smart-city", 6 },
                    { "vinmec-ha-long", "Bệnh viện Đa khoa Quốc tế Vinmec Hạ Long", "10A Lê Thánh Tông, phường Hồng Gai, Quảng Ninh", "Quảng Ninh", "02033828188", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-quoc-te-vinmec-ha-long", 7 },
                    { "vinmec-hai-phong", "Bệnh viện Đa khoa Quốc tế Vinmec Hải Phòng", "Đường Bùi Viện, phường An Biên, Hải Phòng", "Hải Phòng", "02257309888", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-vinmec-hai-phong", 8 },
                    { "vinmec-nha-trang", "Bệnh viện Đa khoa Quốc tế Vinmec Nha Trang", "Đường Trần Phú, tổ dân phố 1 Tây Sơn, phường Nha Trang, Khánh Hòa", "Khánh Hòa", "02583900168", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-vinmec-nha-trang", 9 },
                    { "vinmec-da-nang", "Bệnh viện Đa khoa Quốc tế Vinmec Đà Nẵng", "Đường 30 tháng 4, khu dân cư số 4, phường Hòa Cường, Đà Nẵng", "Đà Nẵng", "02363711111", "https://www.vinmec.com/vie/co-so-y-te/benh-vien-da-khoa-vinmec-da-nang", 10 },
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DirectoryClinics");

            migrationBuilder.DropTable(
                name: "DirectoryProductSizes");

            migrationBuilder.DropTable(
                name: "DirectoryProducts");
        }
    }
}
