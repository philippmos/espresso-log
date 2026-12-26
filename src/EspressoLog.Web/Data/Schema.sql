-- Schema für den Espresso Shot Log. Idempotent: läuft bei jedem Start durch.
-- Struktur: beans (Sorte) → bean_batches (Packung) → shots (Bezug).

CREATE TABLE IF NOT EXISTS beans
(
    id         integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name       text        NOT NULL CHECK (length(btrim(name)) > 0),
    roaster    text,
    notes      text,
    is_active  boolean     NOT NULL DEFAULT true,
    created_at timestamptz NOT NULL DEFAULT now()
);

CREATE UNIQUE INDEX IF NOT EXISTS ux_beans_name
    ON beans (lower(btrim(name)), lower(btrim(coalesce(roaster, ''))));

-- Eine Packung = eine gekaufte Tüte mit ihrem eigenen Röstdatum.
CREATE TABLE IF NOT EXISTS bean_batches
(
    id          integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    bean_id     integer     NOT NULL REFERENCES beans (id) ON DELETE CASCADE,
    roast_date  date,
    weight_g    numeric(6, 1) CHECK (weight_g IS NULL OR weight_g > 0),
    price_eur   numeric(6, 2) CHECK (price_eur IS NULL OR price_eur >= 0),
    notes       text,
    is_finished boolean     NOT NULL DEFAULT false,
    created_at  timestamptz NOT NULL DEFAULT now()
);

CREATE TABLE IF NOT EXISTS shots
(
    id              integer GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    batch_id        integer      NOT NULL REFERENCES bean_batches (id) ON DELETE RESTRICT,
    brewed_at       timestamptz  NOT NULL DEFAULT now(),
    grind_setting   numeric(5, 2) NOT NULL CHECK (grind_setting >= 0),
    dose_g          numeric(5, 2) NOT NULL CHECK (dose_g > 0),
    yield_g         numeric(6, 2) NOT NULL CHECK (yield_g > 0),
    shot_time_s     integer      NOT NULL CHECK (shot_time_s > 0),
    -- Teil der Bezugszeit; 0 = ohne Preinfusion.
    preinfusion_s   integer      NOT NULL DEFAULT 0 CHECK (preinfusion_s >= 0),
    temp_level      smallint     NOT NULL CHECK (temp_level BETWEEN 0 AND 2),
    -- 0 = Doppelauslauf, 1 = Bodenlos (Enum Portafilter).
    portafilter     smallint     NOT NULL DEFAULT 0 CHECK (portafilter BETWEEN 0 AND 1),
    channeling      boolean      NOT NULL DEFAULT false,
    acidity         smallint CHECK (acidity BETWEEN 1 AND 5),
    bitterness      smallint CHECK (bitterness BETWEEN 1 AND 5),
    body            smallint CHECK (body BETWEEN 1 AND 5),
    overall         smallint CHECK (overall BETWEEN 1 AND 10),
    notes           text,
    next_adjustment text,
    is_favorite     boolean      NOT NULL DEFAULT false,
    created_at      timestamptz  NOT NULL DEFAULT now(),
    -- Entspricht der grauen Spalte "Ratio" im Excel: rechnet sich selbst.
    ratio           numeric(6, 3) GENERATED ALWAYS AS (round(yield_g / dose_g, 3)) STORED
);

-- ---------------------------------------------------------------------------
-- Migration: Röstdatum von der Bohne auf die Packung umstellen.
-- Läuft nur, solange die alten Spalten noch existieren; danach No-ops.
-- EXECUTE, damit Postgres die Anweisungen nicht schon beim Parsen auflöst.
-- ---------------------------------------------------------------------------

DO $$
BEGIN
    -- Je Bohne eine Packung aus dem bisherigen Röstdatum ableiten.
    IF EXISTS (SELECT 1 FROM information_schema.columns
               WHERE table_name = 'beans' AND column_name = 'roast_date')
    THEN
        EXECUTE '
            INSERT INTO bean_batches (bean_id, roast_date)
            SELECT b.id, b.roast_date
            FROM beans b
            WHERE NOT EXISTS (SELECT 1 FROM bean_batches bb WHERE bb.bean_id = b.id)';
    END IF;
END $$;

ALTER TABLE shots ADD COLUMN IF NOT EXISTS batch_id integer REFERENCES bean_batches (id) ON DELETE RESTRICT;

DO $$
BEGIN
    -- Bestehende Bezüge der jeweils ersten Packung ihrer Bohne zuordnen.
    IF EXISTS (SELECT 1 FROM information_schema.columns
               WHERE table_name = 'shots' AND column_name = 'bean_id')
    THEN
        EXECUTE '
            UPDATE shots s
            SET batch_id = (SELECT bb.id FROM bean_batches bb
                            WHERE bb.bean_id = s.bean_id
                            ORDER BY bb.id
                            LIMIT 1)
            WHERE s.batch_id IS NULL';

        EXECUTE 'ALTER TABLE shots DROP COLUMN bean_id';
    END IF;

    -- Erst zur Pflichtangabe machen, wenn wirklich jeder Bezug zugeordnet ist.
    IF EXISTS (SELECT 1 FROM information_schema.columns
               WHERE table_name = 'shots' AND column_name = 'batch_id' AND is_nullable = 'YES')
       AND NOT EXISTS (SELECT 1 FROM shots WHERE batch_id IS NULL)
    THEN
        ALTER TABLE shots ALTER COLUMN batch_id SET NOT NULL;
    END IF;
END $$;

ALTER TABLE beans DROP COLUMN IF EXISTS roast_date;

-- Migration: Siebträger & Channeling nachrüsten. Bestand gilt als Doppelauslauf ohne Channeling.
ALTER TABLE shots ADD COLUMN IF NOT EXISTS portafilter smallint NOT NULL DEFAULT 0 CHECK (portafilter BETWEEN 0 AND 1);
ALTER TABLE shots ADD COLUMN IF NOT EXISTS channeling boolean NOT NULL DEFAULT false;

-- Migration: Preinfusion nachrüsten. Bestand gilt als ohne Preinfusion.
ALTER TABLE shots ADD COLUMN IF NOT EXISTS preinfusion_s integer NOT NULL DEFAULT 0 CHECK (preinfusion_s >= 0);

-- Migration: Preis der Packung – zusammen mit der Füllmenge ergibt sich der Preis je Bezug.
ALTER TABLE bean_batches ADD COLUMN IF NOT EXISTS price_eur numeric(6, 2) CHECK (price_eur IS NULL OR price_eur >= 0);

-- ---------------------------------------------------------------------------

CREATE INDEX IF NOT EXISTS ix_bean_batches_bean
    ON bean_batches (bean_id, roast_date DESC NULLS LAST, id DESC);

CREATE INDEX IF NOT EXISTS ix_shots_brewed_at ON shots (brewed_at DESC);
CREATE INDEX IF NOT EXISTS ix_shots_batch_brewed ON shots (batch_id, brewed_at DESC);

-- Startbestand aus dem bisherigen Excel-Log, nur solange noch gar keine Bohne erfasst ist.
WITH seeded AS (
    INSERT INTO beans (name, roaster)
    SELECT 'Albtaler Cuvée', 'Herzogkaffee'
    WHERE NOT EXISTS (SELECT 1 FROM beans)
    RETURNING id
)
INSERT INTO bean_batches (bean_id)
SELECT id FROM seeded;
