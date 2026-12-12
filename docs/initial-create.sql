CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" character varying(150) NOT NULL,
    "ProductVersion" character varying(32) NOT NULL,
    CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY ("MigrationId")
);

START TRANSACTION;
CREATE TABLE "Customers" (
    "Id" uuid NOT NULL,
    "Code" text NOT NULL,
    "Name" text NOT NULL,
    "TaxCode" text,
    "Address" text,
    "RepresentativeName" text,
    "ContactInfo" text,
    "Status" text NOT NULL,
    CONSTRAINT "PK_Customers" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_Customers_Status" CHECK ("Status" IN ('Active', 'Inactive'))
);

CREATE TABLE "Contracts" (
    "Id" uuid NOT NULL,
    "ContractNo" text NOT NULL,
    "CustomerId" uuid NOT NULL,
    "StartDate" date,
    "EndDate" date,
    "Status" text NOT NULL,
    "Value" numeric(18,2),
    "PaymentTerms" text,
    "ServiceTerms" text,
    CONSTRAINT "PK_Contracts" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_Contracts_Status" CHECK ("Status" IN ('Draft', 'PendingApproval', 'RevisionRequested', 'Rejected', 'Approved', 'Active', 'Cancelled', 'Expired')),
    CONSTRAINT "FK_Contracts_Customers_CustomerId" FOREIGN KEY ("CustomerId") REFERENCES "Customers" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "ContractAttachments" (
    "Id" uuid NOT NULL,
    "ContractId" uuid NOT NULL,
    "FileName" text NOT NULL,
    "StorageKey" text NOT NULL,
    CONSTRAINT "PK_ContractAttachments" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ContractAttachments_Contracts_ContractId" FOREIGN KEY ("ContractId") REFERENCES "Contracts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PriceLists" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL,
    "ContractId" uuid NOT NULL,
    "EffectiveDate" date NOT NULL,
    "EndDate" date NOT NULL,
    "Version" integer NOT NULL,
    "Status" text NOT NULL,
    CONSTRAINT "PK_PriceLists" PRIMARY KEY ("Id"),
    CONSTRAINT "CK_PriceLists_Status" CHECK ("Status" IN ('Draft', 'Submitted', 'Approved', 'Effective', 'Superseded', 'Rejected', 'Expired')),
    CONSTRAINT "FK_PriceLists_Contracts_ContractId" FOREIGN KEY ("ContractId") REFERENCES "Contracts" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "PriceItems" (
    "Id" uuid NOT NULL,
    "PriceListId" uuid NOT NULL,
    "ServiceCode" text NOT NULL,
    "UnitPrice" numeric(18,2) NOT NULL,
    CONSTRAINT "PK_PriceItems" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_PriceItems_PriceLists_PriceListId" FOREIGN KEY ("PriceListId") REFERENCES "PriceLists" ("Id") ON DELETE RESTRICT
);

CREATE INDEX "IX_ContractAttachments_ContractId" ON "ContractAttachments" ("ContractId");

CREATE UNIQUE INDEX "IX_Contracts_ContractNo" ON "Contracts" ("ContractNo");

CREATE INDEX "IX_Contracts_CustomerId" ON "Contracts" ("CustomerId");

CREATE UNIQUE INDEX "IX_Customers_Code" ON "Customers" ("Code");

CREATE INDEX "IX_PriceItems_PriceListId" ON "PriceItems" ("PriceListId");

CREATE INDEX "IX_PriceLists_ContractId" ON "PriceLists" ("ContractId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261127115128_InitialCreate', '10.0.15');

COMMIT;

