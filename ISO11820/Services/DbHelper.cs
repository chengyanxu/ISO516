using ISO11820.Models;
using Microsoft.Data.Sqlite;

namespace ISO11820.Services;

public class DbHelper
{
    private readonly string _connStr;

    public DbHelper(string dbPath)
    {
        _connStr = $"Data Source={dbPath}";
    }

    public void InitializeDatabase()
    {
        using var conn = OpenConnection();
        ExecuteNonQuery(conn, """
            CREATE TABLE IF NOT EXISTS "operators" (
                "userid"    TEXT NOT NULL,
                "username"  TEXT NOT NULL,
                "pwd"       TEXT NOT NULL,
                "usertype"  TEXT NOT NULL
            );
            """);

        ExecuteNonQuery(conn, """
            CREATE TABLE IF NOT EXISTS "apparatus" (
                "apparatusid"   INTEGER NOT NULL CONSTRAINT "PK_apparatus" PRIMARY KEY,
                "innernumber"   TEXT NOT NULL,
                "apparatusname" TEXT NOT NULL,
                "checkdatef"    date NOT NULL,
                "checkdatet"    date NOT NULL,
                "pidport"       TEXT NOT NULL,
                "powerport"     TEXT NOT NULL,
                "constpower"    INTEGER NULL
            );
            """);

        ExecuteNonQuery(conn, """
            CREATE TABLE IF NOT EXISTS "productmaster" (
                "productid"   TEXT NOT NULL CONSTRAINT "PK_productmaster" PRIMARY KEY,
                "productname" TEXT NOT NULL,
                "specific"    TEXT NOT NULL,
                "diameter"    REAL NOT NULL,
                "height"      REAL NOT NULL,
                "flag"        TEXT NULL
            );
            """);

        ExecuteNonQuery(conn, """
            CREATE TABLE IF NOT EXISTS "testmaster" (
                "productid"        TEXT NOT NULL,
                "testid"           TEXT NOT NULL,
                "testdate"         date NOT NULL,
                "ambtemp"          REAL NOT NULL,
                "ambhumi"          REAL NOT NULL,
                "according"        TEXT NOT NULL,
                "operator"         TEXT NOT NULL,
                "apparatusid"      TEXT NOT NULL,
                "apparatusname"    TEXT NOT NULL,
                "apparatuschkdate" date NOT NULL,
                "rptno"            TEXT NOT NULL,
                "preweight"        REAL NOT NULL,
                "postweight"       REAL NOT NULL,
                "lostweight"       REAL NOT NULL,
                "lostweight_per"   REAL NOT NULL,
                "totaltesttime"    INTEGER NOT NULL,
                "constpower"       INTEGER NOT NULL,
                "phenocode"        TEXT NOT NULL,
                "flametime"        INTEGER NOT NULL,
                "flameduration"    INTEGER NOT NULL,
                "maxtf1"           REAL NOT NULL,
                "maxtf2"           REAL NOT NULL,
                "maxts"            REAL NOT NULL,
                "maxtc"            REAL NOT NULL,
                "maxtf1_time"      INTEGER NOT NULL,
                "maxtf2_time"      INTEGER NOT NULL,
                "maxts_time"       INTEGER NOT NULL,
                "maxtc_time"       INTEGER NOT NULL,
                "finaltf1"         REAL NOT NULL,
                "finaltf2"         REAL NOT NULL,
                "finalts"          REAL NOT NULL,
                "finaltc"          REAL NOT NULL,
                "finaltf1_time"    INTEGER NOT NULL,
                "finaltf2_time"    INTEGER NOT NULL,
                "finalts_time"     INTEGER NOT NULL,
                "finaltc_time"     INTEGER NOT NULL,
                "deltatf1"         REAL NOT NULL,
                "deltatf2"         REAL NOT NULL,
                "deltatf"          REAL NOT NULL,
                "deltats"          REAL NOT NULL,
                "deltatc"          REAL NOT NULL,
                "memo"             TEXT NULL,
                "flag"             TEXT NULL,
                CONSTRAINT "PK_testmaster" PRIMARY KEY ("productid", "testid"),
                CONSTRAINT "FK_testmaster_productmaster" FOREIGN KEY ("productid") REFERENCES "productmaster" ("productid")
            );
            CREATE INDEX IF NOT EXISTS "IX_Testmaster_Testdate" ON "testmaster" ("testdate");
            CREATE INDEX IF NOT EXISTS "IX_Testmaster_Operator" ON "testmaster" ("operator");
            CREATE INDEX IF NOT EXISTS "IX_Testmaster_Testdate_Productid" ON "testmaster" ("testdate", "productid");
            """);

        ExecuteNonQuery(conn, """
            CREATE TABLE IF NOT EXISTS "sensors" (
                "sensorid"    INTEGER NOT NULL CONSTRAINT "PK_sensors" PRIMARY KEY,
                "sensorname"  TEXT NOT NULL,
                "dispname"    TEXT NOT NULL,
                "sensorgroup" TEXT NOT NULL,
                "unit"        TEXT NOT NULL,
                "discription" TEXT NOT NULL,
                "flag"        TEXT NOT NULL,
                "signalzero"  REAL NOT NULL,
                "signalspan"  REAL NOT NULL,
                "outputzero"  REAL NOT NULL,
                "outputspan"  REAL NOT NULL,
                "outputvalue" REAL NOT NULL,
                "inputvalue"  REAL NOT NULL,
                "signaltype"  INTEGER NOT NULL
            );
            """);

        ExecuteNonQuery(conn, """
            CREATE TABLE IF NOT EXISTS "CalibrationRecords" (
                "Id"                 TEXT NOT NULL CONSTRAINT "PK_CalibrationRecords" PRIMARY KEY,
                "CalibrationDate"    TEXT NOT NULL,
                "CalibrationType"    TEXT NOT NULL,
                "ApparatusId"        INTEGER NOT NULL,
                "Operator"           TEXT NOT NULL,
                "TemperatureData"    TEXT NOT NULL,
                "UniformityResult"   REAL NULL,
                "MaxDeviation"       REAL NULL,
                "AverageTemperature" REAL NULL,
                "PassedCriteria"     INTEGER NOT NULL,
                "Remarks"            TEXT NOT NULL,
                "CreatedAt"          TEXT NOT NULL,
                "TempA1" REAL NULL, "TempA2" REAL NULL, "TempA3" REAL NULL,
                "TempB1" REAL NULL, "TempB2" REAL NULL, "TempB3" REAL NULL,
                "TempC1" REAL NULL, "TempC2" REAL NULL, "TempC3" REAL NULL,
                "TAvg" REAL NULL,
                "TAvgAxis1" REAL NULL, "TAvgAxis2" REAL NULL, "TAvgAxis3" REAL NULL,
                "TAvgLevela" REAL NULL, "TAvgLevelb" REAL NULL, "TAvgLevelc" REAL NULL,
                "TDevAxis1" REAL NULL, "TDevAxis2" REAL NULL, "TDevAxis3" REAL NULL,
                "TDevLevela" REAL NULL, "TDevLevelb" REAL NULL, "TDevLevelc" REAL NULL,
                "TAvgDevAxis" REAL NULL, "TAvgDevLevel" REAL NULL,
                "CenterTempData" TEXT NULL,
                "Memo" TEXT NULL
            );
            CREATE INDEX IF NOT EXISTS "IX_CalibrationRecord_Date" ON "CalibrationRecords" ("CalibrationDate");
            CREATE INDEX IF NOT EXISTS "IX_CalibrationRecord_Operator" ON "CalibrationRecords" ("Operator");
            """);

        SeedInitialData(conn);
    }

    private static void SeedInitialData(SqliteConnection conn)
    {
        ExecuteNonQuery(conn, """
            INSERT INTO operators (userid, username, pwd, usertype)
            SELECT '1', 'admin', '123456', 'admin'
            WHERE NOT EXISTS (SELECT 1 FROM operators WHERE username = 'admin');
            INSERT INTO operators (userid, username, pwd, usertype)
            SELECT '2', 'experimenter', '123456', 'operator'
            WHERE NOT EXISTS (SELECT 1 FROM operators WHERE username = 'experimenter');
            """);

        ExecuteNonQuery(conn, """
            INSERT OR IGNORE INTO apparatus VALUES (0, 'FURNACE-01', '一号试验炉',
                date('now'), date('now', '+1 year'), 'COM9', 'COM9', 2048);
            """);

        var sensorSeeds = new (int id, string name, string disp, string group)[]
        {
            (0, "Sensor0", "炉温1", "采集"),
            (1, "Sensor1", "炉温2", "采集"),
            (2, "Sensor2", "表面温度", "采集"),
            (3, "Sensor3", "中心温度", "采集"),
            (16, "Sensor16", "校准温度", "校准")
        };

        foreach (var (id, name, disp, group) in sensorSeeds)
        {
            ExecuteNonQuery(conn, $"""
                INSERT OR IGNORE INTO sensors VALUES ({id},'{name}','{disp}','{group}','℃','{disp}','启用',0,0,0,1000,0,0,4);
                """);
        }

        for (var i = 4; i <= 15; i++)
        {
            ExecuteNonQuery(conn, $"""
                INSERT OR IGNORE INTO sensors VALUES ({i},'Sensor{i}','备用通道{i + 1}','采集','℃','备用通道{i + 1}','启用',0,0,0,1000,0,0,4);
                """);
        }
    }

    public bool Login(string username, string pwd, out string userid, out string usertype)
    {
        userid = "";
        usertype = "";
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT userid, usertype FROM operators WHERE username=$name AND pwd=$pwd";
        cmd.Parameters.AddWithValue("$name", username);
        cmd.Parameters.AddWithValue("$pwd", pwd);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return false;
        userid = reader.GetString(0);
        usertype = reader.GetString(1);
        return true;
    }

    public (string InnerNumber, string ApparatusName, DateTime CheckDate, int? ConstPower)? GetApparatus()
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT innernumber, apparatusname, checkdatef, constpower FROM apparatus LIMIT 1";
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;
        return (
            reader.GetString(0),
            reader.GetString(1),
            DateTime.Parse(reader.GetString(2)),
            reader.IsDBNull(3) ? null : reader.GetInt32(3)
        );
    }

    public void UpsertProduct(string productId, string productName, string specific, double diameter, double height)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO productmaster (productid, productname, specific, diameter, height)
            VALUES ($pid, $name, $spec, $dia, $h)
            ON CONFLICT(productid) DO UPDATE SET
                productname=$name, specific=$spec, diameter=$dia, height=$h;
            """;
        cmd.Parameters.AddWithValue("$pid", productId);
        cmd.Parameters.AddWithValue("$name", productName);
        cmd.Parameters.AddWithValue("$spec", specific);
        cmd.Parameters.AddWithValue("$dia", diameter);
        cmd.Parameters.AddWithValue("$h", height);
        cmd.ExecuteNonQuery();
    }

    public void InsertTest(CurrentTestInfo test, int constPower)
    {
        var apparatus = GetApparatus();
        var innerNumber = apparatus?.InnerNumber ?? "FURNACE-01";
        var apparatusName = apparatus?.ApparatusName ?? "一号试验炉";
        var checkDate = apparatus?.CheckDate ?? DateTime.Today;

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            INSERT INTO testmaster
                (productid, testid, testdate, operator, ambtemp, ambhumi,
                 according, apparatusid, apparatusname, apparatuschkdate, rptno,
                 preweight, postweight, lostweight, lostweight_per,
                 totaltesttime, constpower, phenocode, flametime, flameduration,
                 maxtf1,maxtf2,maxts,maxtc,
                 maxtf1_time,maxtf2_time,maxts_time,maxtc_time,
                 finaltf1,finaltf2,finalts,finaltc,
                 finaltf1_time,finaltf2_time,finalts_time,finaltc_time,
                 deltatf1,deltatf2,deltatf,deltats,deltatc, flag)
            VALUES
                ($pid,$tid,date('now'),$op,$ambtemp,$ambhumi,
                 'ISO 11820:2022',$appid,$appname,$chkdate,$rptno,
                 $prewt,0,0,0,
                 0,$cp,'',0,0,
                 0,0,0,0,0,0,0,0,
                 0,0,0,0,0,0,0,0,
                 0,0,0,0,0, NULL);
            """;
        cmd.Parameters.AddWithValue("$pid", test.ProductId);
        cmd.Parameters.AddWithValue("$tid", test.TestId);
        cmd.Parameters.AddWithValue("$op", test.Operator);
        cmd.Parameters.AddWithValue("$ambtemp", test.AmbTemp);
        cmd.Parameters.AddWithValue("$ambhumi", test.AmbHumi);
        cmd.Parameters.AddWithValue("$appid", innerNumber);
        cmd.Parameters.AddWithValue("$appname", apparatusName);
        cmd.Parameters.AddWithValue("$chkdate", checkDate.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$rptno", test.ProductId);
        cmd.Parameters.AddWithValue("$prewt", test.PreWeight);
        cmd.Parameters.AddWithValue("$cp", constPower);
        cmd.ExecuteNonQuery();
    }

    public void UpdateTestCompletion(CurrentTestInfo test, TemperatureSnapshot final, TestResultData result,
        double maxTf1, double maxTf2, double maxTs, double maxTc,
        int maxTf1Time, int maxTf2Time, int maxTsTime, int maxTcTime,
        double deltaTf1, double deltaTf2, double deltaTs, double deltaTc)
    {
        var lostWeight = test.PreWeight - result.PostWeight;
        var lostPer = test.PreWeight > 0 ? lostWeight / test.PreWeight * 100 : 0;

        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            UPDATE testmaster SET
                postweight=$post, lostweight=$lost, lostweight_per=$lostper,
                deltatf=$dtf, deltats=$dts, deltatc=$dtc, deltatf1=$dtf1, deltatf2=$dtf2,
                totaltesttime=$time, phenocode=$pheno, flametime=$ft, flameduration=$fd,
                maxtf1=$max1, maxtf2=$max2, maxts=$maxs, maxtc=$maxc,
                maxtf1_time=$mt1, maxtf2_time=$mt2, maxts_time=$mts, maxtc_time=$mtc,
                finaltf1=$f1, finaltf2=$f2, finalts=$fs, finaltc=$fc,
                finaltf1_time=$time, finaltf2_time=$time, finalts_time=$time, finaltc_time=$time,
                memo=$memo, flag='10000000'
            WHERE productid=$pid AND testid=$tid;
            """;
        cmd.Parameters.AddWithValue("$post", result.PostWeight);
        cmd.Parameters.AddWithValue("$lost", lostWeight);
        cmd.Parameters.AddWithValue("$lostper", lostPer);
        cmd.Parameters.AddWithValue("$dtf", deltaTs);
        cmd.Parameters.AddWithValue("$dts", deltaTs);
        cmd.Parameters.AddWithValue("$dtc", deltaTc);
        cmd.Parameters.AddWithValue("$dtf1", deltaTf1);
        cmd.Parameters.AddWithValue("$dtf2", deltaTf2);
        cmd.Parameters.AddWithValue("$time", test.TotalTestTime);
        cmd.Parameters.AddWithValue("$pheno", result.Phenocode);
        cmd.Parameters.AddWithValue("$ft", result.FlameTime);
        cmd.Parameters.AddWithValue("$fd", result.FlameDuration);
        cmd.Parameters.AddWithValue("$max1", maxTf1);
        cmd.Parameters.AddWithValue("$max2", maxTf2);
        cmd.Parameters.AddWithValue("$maxs", maxTs);
        cmd.Parameters.AddWithValue("$maxc", maxTc);
        cmd.Parameters.AddWithValue("$mt1", maxTf1Time);
        cmd.Parameters.AddWithValue("$mt2", maxTf2Time);
        cmd.Parameters.AddWithValue("$mts", maxTsTime);
        cmd.Parameters.AddWithValue("$mtc", maxTcTime);
        cmd.Parameters.AddWithValue("$f1", final.TF1);
        cmd.Parameters.AddWithValue("$f2", final.TF2);
        cmd.Parameters.AddWithValue("$fs", final.TS);
        cmd.Parameters.AddWithValue("$fc", final.TC);
        cmd.Parameters.AddWithValue("$memo", result.Memo);
        cmd.Parameters.AddWithValue("$pid", test.ProductId);
        cmd.Parameters.AddWithValue("$tid", test.TestId);
        cmd.ExecuteNonQuery();
    }

    public void UpdateTestTotalTime(string productId, string testId, int totalTime)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "UPDATE testmaster SET totaltesttime=$t WHERE productid=$pid AND testid=$tid";
        cmd.Parameters.AddWithValue("$t", totalTime);
        cmd.Parameters.AddWithValue("$pid", productId);
        cmd.Parameters.AddWithValue("$tid", testId);
        cmd.ExecuteNonQuery();
    }

    public List<string> GetOperators()
    {
        var list = new List<string>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT DISTINCT username FROM operators ORDER BY username";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add(reader.GetString(0));
        return list;
    }

    public List<TestHistoryRow> QueryTests(DateTime from, DateTime to, string productId = "", string operatorName = "")
    {
        var result = new List<TestHistoryRow>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT t.testid, t.productid, COALESCE(p.productname, ''), t.testdate, t.operator,
                   t.totaltesttime, t.lostweight_per, t.deltatf, t.flag
            FROM testmaster t
            LEFT JOIN productmaster p ON t.productid = p.productid
            WHERE date(t.testdate) BETWEEN date($from) AND date($to)
              AND ($pid = '' OR t.productid LIKE '%' || $pid || '%')
              AND ($op = '' OR t.operator = $op)
            ORDER BY t.testdate DESC, t.testid DESC;
            """;
        cmd.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd"));
        cmd.Parameters.AddWithValue("$pid", productId);
        cmd.Parameters.AddWithValue("$op", operatorName);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
        {
            result.Add(new TestHistoryRow
            {
                TestId = reader.GetString(0),
                ProductId = reader.GetString(1),
                ProductName = reader.GetString(2),
                TestDate = DateTime.Parse(reader.GetString(3)),
                Operator = reader.GetString(4),
                TotalTestTime = reader.GetInt32(5),
                LostWeightPer = reader.GetDouble(6),
                DeltaTf = reader.GetDouble(7),
                Flag = reader.IsDBNull(8) ? null : reader.GetString(8)
            });
        }
        return result;
    }

    public void SaveCalibrationRecord(string operatorName, double calTemp, string remarks)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        var id = Guid.NewGuid().ToString();
        var now = DateTime.Now.ToString("o");
        cmd.CommandText = """
            INSERT INTO CalibrationRecords
                (Id, CalibrationDate, CalibrationType, ApparatusId, Operator,
                 TemperatureData, PassedCriteria, Remarks, CreatedAt)
            VALUES ($id, $date, 'Surface', 0, $op, $data, 1, $remarks, $created);
            """;
        cmd.Parameters.AddWithValue("$id", id);
        cmd.Parameters.AddWithValue("$date", now);
        cmd.Parameters.AddWithValue("$op", operatorName);
        cmd.Parameters.AddWithValue("$data", $"[{{\"Temp\":{calTemp:F1}}}]");
        cmd.Parameters.AddWithValue("$remarks", remarks);
        cmd.Parameters.AddWithValue("$created", now);
        cmd.ExecuteNonQuery();
    }

    public List<(string Date, string Operator, string Remarks)> GetCalibrationHistory()
    {
        var list = new List<(string, string, string)>();
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = "SELECT CalibrationDate, Operator, Remarks FROM CalibrationRecords ORDER BY CalibrationDate DESC";
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            list.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        return list;
    }

    public string? GetTestDetail(string productId, string testId)
    {
        using var conn = OpenConnection();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            SELECT t.testid, t.productid, COALESCE(p.productname, ''), t.testdate, t.operator,
                   t.ambtemp, t.ambhumi, t.preweight, t.postweight, t.lostweight_per,
                   t.totaltesttime, t.deltatf, t.deltats, t.deltatc, t.maxtf1, t.maxts, t.memo, t.flag
            FROM testmaster t
            LEFT JOIN productmaster p ON t.productid = p.productid
            WHERE t.productid = $pid AND t.testid = $tid;
            """;
        cmd.Parameters.AddWithValue("$pid", productId);
        cmd.Parameters.AddWithValue("$tid", testId);
        using var reader = cmd.ExecuteReader();
        if (!reader.Read()) return null;

        return
            $"试验ID：{reader.GetString(0)}\n" +
            $"样品编号：{reader.GetString(1)}\n" +
            $"样品名称：{reader.GetString(2)}\n" +
            $"试验日期：{reader.GetString(3)}\n" +
            $"操作员：{reader.GetString(4)}\n" +
            $"环境温度：{reader.GetDouble(5):F1} ℃    环境湿度：{reader.GetDouble(6):F1} %\n" +
            $"试验前质量：{reader.GetDouble(7):F1} g    试验后质量：{reader.GetDouble(8):F1} g\n" +
            $"失重率：{reader.GetDouble(9):F2} %\n" +
            $"试验时长：{reader.GetInt32(10)} 秒\n" +
            $"炉温1温升：{reader.GetDouble(11):F1} ℃    表面温升：{reader.GetDouble(12):F1} ℃    中心温升：{reader.GetDouble(13):F1} ℃\n" +
            $"最高炉温1：{reader.GetDouble(14):F1} ℃    最高表面温：{reader.GetDouble(15):F1} ℃\n" +
            $"备注：{(reader.IsDBNull(16) ? "" : reader.GetString(16))}\n" +
            $"状态：{(reader.IsDBNull(17) || reader.GetString(17) != "10000000" ? "未完成" : "已保存")}";
    }

    private SqliteConnection OpenConnection()
    {
        var conn = new SqliteConnection(_connStr);
        conn.Open();
        return conn;
    }

    private static void ExecuteNonQuery(SqliteConnection conn, string sql)
    {
        using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        cmd.ExecuteNonQuery();
    }
}
