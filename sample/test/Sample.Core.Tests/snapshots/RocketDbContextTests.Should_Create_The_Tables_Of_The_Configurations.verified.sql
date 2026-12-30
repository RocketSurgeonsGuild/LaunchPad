CREATE TABLE "Rockets" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_Rockets" PRIMARY KEY,
    "SerialNumber" TEXT NOT NULL,
    "Type" INTEGER NOT NULL,
    "Version" TEXT NOT NULL
);


CREATE TABLE "LaunchRecords" (
    "Id" TEXT NOT NULL CONSTRAINT "PK_LaunchRecords" PRIMARY KEY,
    "Partner" TEXT NULL,
    "Payload" TEXT NULL,
    "PayloadWeightKg" INTEGER NOT NULL,
    "ActualLaunchDate" INTEGER NULL,
    "ScheduledLaunchDate" INTEGER NOT NULL,
    "RocketId" TEXT NOT NULL,
    "Version" TEXT NOT NULL,
    CONSTRAINT "FK_LaunchRecords_Rockets_RocketId" FOREIGN KEY ("RocketId") REFERENCES "Rockets" ("Id") ON DELETE CASCADE
);


CREATE INDEX "IX_LaunchRecords_RocketId" ON "LaunchRecords" ("RocketId");


