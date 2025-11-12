using MySql.Data.MySqlClient;
using System;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;

public sealed class Util_local
{
    // -------------------------------------------------------------------------
    // ASTM / HL7 Communication Constants
    // -------------------------------------------------------------------------
    public const byte ENQ = 5;
    public const byte ACK = 6;
    public const byte NAK = 21;
    public const byte EOT = 4;
    public const byte ETX = 3;
    public const byte ETB = 23;
    public const byte STX = 2;
    public const byte NEWLINE = 10;

    public static readonly byte[] ACK_BUFF = new byte[] { 6 };
    public static readonly byte[] ENQ_BUFF = new byte[] { 5 };
    public static readonly byte[] NAK_BUFF = new byte[] { 21 };
    public static readonly byte[] EOT_BUFF = new byte[] { 4 };

    private string ITDincreptvalue = "";
    public static string decreptvalue = "";

    // -------------------------------------------------------------------------
    // CONFIGURATION HELPERS
    // -------------------------------------------------------------------------
    public static string getConString()
    {
        return getApp("ConnectionString");
    }

    public static string getApp(string key)
    {
        return ConfigurationManager.AppSettings[key];
    }

    public static void setApp(string key, string value)
    {
        Configuration configuration = ConfigurationManager.OpenExeConfiguration(ConfigurationUserLevel.None);
        if (configuration.AppSettings.Settings[key] != null)
            configuration.AppSettings.Settings[key].Value = value;
        else
            configuration.AppSettings.Settings.Add(key, value);
        configuration.Save();
    }

    // -------------------------------------------------------------------------
    // ENCRYPTION / DECRYPTION (DES)
    // -------------------------------------------------------------------------
    // -------------------------------------------------------------------------
    // ENCRYPTION / DECRYPTION (DES)
    // -------------------------------------------------------------------------
    private static readonly string Key = "abcd1234";   // 8-byte key for DES
    private static readonly string IV = "1234abcd";    // 8-byte IV for DES
    public static string EncryptData(string data)
    {
        byte[] rgbIV = Encoding.UTF8.GetBytes(IV);
        byte[] rgbKey = Encoding.UTF8.GetBytes(Key);
        byte[] bytes = Encoding.UTF8.GetBytes(data);

        using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
        using (MemoryStream ms = new MemoryStream())
        using (CryptoStream cs = new CryptoStream(ms, des.CreateEncryptor(rgbKey, rgbIV), CryptoStreamMode.Write))
        {
            cs.Write(bytes, 0, bytes.Length);
            cs.FlushFinalBlock();
            return Convert.ToBase64String(ms.ToArray());
        }
    }
    public static string DecryptData(string data)
    {
        if (string.IsNullOrWhiteSpace(data))
            return "";

        try
        {
            if (!IsBase64String(data))
                return data; // plain text, return as-is

            byte[] rgbIV = Encoding.UTF8.GetBytes(IV);
            byte[] rgbKey = Encoding.UTF8.GetBytes(Key);
            byte[] array = Convert.FromBase64String(data.Replace(" ", "+"));

            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            using (MemoryStream ms = new MemoryStream())
            using (CryptoStream cs = new CryptoStream(ms, des.CreateDecryptor(rgbKey, rgbIV), CryptoStreamMode.Write))
            {
                cs.Write(array, 0, array.Length);
                cs.FlushFinalBlock();
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }
        catch
        {
            // Return the raw value if decryption fails
            return data;
        }
    }


    private static bool IsBase64String(string input)
    {
        input = input.Trim();
        if (input.Length % 4 != 0) return false;
        return System.Text.RegularExpressions.Regex.IsMatch(input, @"^[a-zA-Z0-9\+/]*={0,2}$");
    }


    // -------------------------------------------------------------------------
    // MYSQL CONNECTION HELPERS
    // -------------------------------------------------------------------------
    public static MySqlConnection GetMySqlCon()
    {
        int retries = 2;
        while (true)
        {
            try
            {
                string server = DecryptData(getApp("server"));
                string port = DecryptData(getApp("port"));
                string uid = DecryptData(getApp("user id"));
                string pwd = DecryptData(getApp("Dbpassword"));
                string db = DecryptData(getApp("database"));

                string connStr = "server=" + server + ";port=" + port + ";user id=" + uid +
                                 ";password=" + pwd + ";database=" + db +
                                 ";SslMode=none;AllowPublicKeyRetrieval=true;" +
                                 "Convert Zero Datetime=true;DefaultCommandTimeout=300;";

                DataLog DD = new DataLog();
                DD.strPrefix = "Check";
                DD.GeneralLog(connStr);

                MySqlConnection con = new MySqlConnection(connStr);
                con.Open();
                return con;
            }
            catch (Exception ex)
            {
                Make_Log("Database connection failed: " + ex.Message);
                if (--retries == 0)
                    throw;
                System.Threading.Thread.Sleep(1000);
            }
        }
    }

    public static void exeQuery(string qstr)
    {
        using (MySqlConnection con = GetMySqlCon())
        using (MySqlCommand cmd = new MySqlCommand(qstr, con))
        {
            cmd.CommandType = CommandType.Text;
            cmd.ExecuteNonQuery();
        }
    }

    public static DataSet getDS(string qstr)
    {
        DataSet ds = new DataSet();
        using (MySqlConnection con = GetMySqlCon())
        using (MySqlDataAdapter da = new MySqlDataAdapter(qstr, con))
        {
            da.Fill(ds);
        }
        return ds;
    }

    public static DataTable getDT(string qstr)
    {
        DataTable dt = new DataTable();
        using (MySqlConnection con = GetMySqlCon())
        using (MySqlDataAdapter da = new MySqlDataAdapter(qstr, con))
        {
            da.Fill(dt);
        }
        return dt;
    }

    public static void exeTnx(MySqlTransaction tnx, string qstr)
    {
        using (MySqlCommand cmd = new MySqlCommand(qstr, tnx.Connection, tnx))
        {
            cmd.CommandType = CommandType.Text;
            cmd.ExecuteNonQuery();
        }
    }

    public static string exeScalar(string qstr)
    {
        using (MySqlConnection con = GetMySqlCon())
        using (MySqlCommand cmd = new MySqlCommand(qstr, con))
        {
            cmd.CommandType = CommandType.Text;
            object result = cmd.ExecuteScalar();
            return GetString(result);
        }
    }

    public static string exeScalarTnx(MySqlTransaction tnx, string qstr)
    {
        using (MySqlCommand cmd = new MySqlCommand(qstr, tnx.Connection, tnx))
        {
            cmd.CommandType = CommandType.Text;
            object result = cmd.ExecuteScalar();
            return GetString(result);
        }
    }

    // -------------------------------------------------------------------------
    // TYPE CONVERSION HELPERS
    // -------------------------------------------------------------------------
    public static int GetInt(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty) return 0;
        return int.Parse(obj.ToString());
    }

    public static long GetLong(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty) return 0L;
        return long.Parse(obj.ToString());
    }

    public static decimal GetDecimal(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty) return 0m;
        return decimal.Parse(obj.ToString());
    }

    public static float GetFloat(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty) return 0f;
        return float.Parse(obj.ToString());
    }

    public static double GetDouble(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty) return 0.0;
        return double.Parse(obj.ToString());
    }

    public static DateTime GetDateTime(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty)
            return GetMinDateTime();
        return DateTime.Parse(obj.ToString());
    }

    public static DateTime GetMinDateTime()
    {
        return DateTime.Parse("01/jan/0001");
    }

    public static string GetString(object obj)
    {
        if (obj == null || Convert.IsDBNull(obj) || obj.ToString().Trim() == string.Empty)
            return "";
        return obj.ToString();
    }

    public static bool GetBoolean(object obj)
    {
        return obj != null && !Convert.IsDBNull(obj) && !(obj.ToString().Trim() == string.Empty) && bool.Parse(obj.ToString());
    }

    public static bool isNumeric(string val)
    {
        double num;
        return double.TryParse(val, NumberStyles.Float, CultureInfo.CurrentCulture, out num);
    }

    // -------------------------------------------------------------------------
    // LOGGING
    // -------------------------------------------------------------------------
    public static void Make_Log(string _msg)
    {
        try
        {
            new DataLog { strPrefix = "Communication" }
                .GeneralLog(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff").PadRight(25) + " : " + _msg);
        }
        catch { }
    }

    // -------------------------------------------------------------------------
    // HEX / ASCII / CHECKSUM UTILITIES
    // -------------------------------------------------------------------------
    public static string ByteArrayToHexString(byte[] data, int length)
    {
        if (data == null || length <= 0)
            return string.Empty;

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < length; i++)
        {
            sb.AppendFormat("{0:X2} ", data[i]);
        }
        return sb.ToString().Trim();
    }

    public static string AsciiToHexString(string ascii)
    {
        if (string.IsNullOrEmpty(ascii))
            return string.Empty;

        StringBuilder sb = new StringBuilder();
        foreach (char c in ascii)
        {
            sb.AppendFormat("{0:X2} ", (int)c);
        }
        return sb.ToString().Trim();
    }

    public static string HexString2Ascii(string hexString)
    {
        hexString = hexString.Replace(" ", "");
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i <= hexString.Length - 2; i += 2)
        {
            sb.Append(Convert.ToChar(int.Parse(hexString.Substring(i, 2), NumberStyles.HexNumber)));
        }
        return sb.ToString();
    }

    public static string ConvertToHex(string asciiString)
    {
        StringBuilder sb = new StringBuilder();
        foreach (char c in asciiString)
            sb.AppendFormat("{0:X2}", (int)c);
        return sb.ToString();
    }

    public static byte[] HexStringToByteArray(string s)
    {
        s = s.Replace(" ", "");
        byte[] buffer = new byte[s.Length / 2];
        for (int i = 0; i < s.Length; i += 2)
            buffer[i / 2] = Convert.ToByte(s.Substring(i, 2), 16);
        return buffer;
    }

    public static string ByteArrayToHexString(byte[] data)
    {
        StringBuilder sb = new StringBuilder(data.Length * 3);
        foreach (byte b in data)
            sb.AppendFormat("{0:X2} ", b);
        return sb.ToString().Trim();
    }

    public static string computeCheckSum(string frame)
    {
        int sum = 0;
        bool stop = false;
        for (int i = 0; i < frame.Length; i++)
        {
            int val = Convert.ToInt32(frame[i]);
            if (val == 2) sum = 0;
            else if (val == 3 || val == 23)
            {
                sum += val;
                stop = true;
            }
            else sum += val;
            if (stop) break;
        }
        string hex = Convert.ToString(sum % 256, 16).ToUpper();
        return (hex.Length == 1) ? "0" + hex : hex;
    }
}
