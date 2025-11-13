using System;
using System.Data;
using System.IO.Ports;
using System.Text;
using System.Text.RegularExpressions;


public class RS232_ARCHITECT
{
    private SerialPort port = new SerialPort();

    private string msg = "";

    private string Machine = "";

    private string sendData = "";

    private bool isTransfer = false;

    public string RacNo;

    public string Pos;

    private string _RequestCode = "";

    private int Prefix = 1;

    private string MsgData = "";

    private int strIndex = 0;

    private DataLog dlMsgLog = new DataLog();

    public void load()
    {
        this.Machine = Util.getApp("Machine");
        this.dlMsgLog.strPrefix = "Trace";
        // Insert(""); // This line was commented out in the original code
        GlobalData.OpenPort();
        this.port = GlobalData.comPort;
        this.port.DataReceived += new SerialDataReceivedEventHandler(this.port_DataReceived);
    }

    private void port_DataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        if (this.port.IsOpen)
        {
            int bytesToRead = this.port.BytesToRead;
            byte[] array = new byte[bytesToRead];
            this.port.Read(array, 0, bytesToRead);
            string text = Util.ByteArrayToHexString(array).Trim();
            GlobalData.DisplayData(text);
            this.msg = this.msg.Trim() + " " + text.Trim();
            this.msg = this.msg.Trim();
            this.dlMsgLog.GeneralLog("Architect :".PadLeft(15, ' ') + Util.HexString2Ascii(text));

            // Handle received messages based on ASTM Protocol codes (in Hex)
            if (text == "05") // ENQ (Enquire)
            {
                text = "";
                this.MsgData = this.MsgData + " " + this.msg;
                this.msg = "";
                this.SendACK();
            }
            else if (this.msg.StartsWith("02") && this.msg.EndsWith("0D 0A")) // STX...ETX/CR/LF message block
            {
                this.MsgData = this.MsgData + " " + this.msg;
                this.msg = "";
                this.SendACK();
            }
            else if (this.msg.StartsWith("05 02") && this.msg.EndsWith("0D 0A")) // ENQ followed by message block
            {
                this.MsgData = this.MsgData + " " + this.msg;
                this.msg = "";
                this.SendACK();
            }
            else if (this.msg.StartsWith("04")) // EOT (End of Transmission)
            {
                this.MsgData = this.MsgData + " " + this.msg;
                this.msg = "";
                // this.SendACK(); // ACK is commented out here
            }
            else if (this.msg.Contains("06")) // ACK (Acknowledge)
            {
                this.msg = "";
                this.MsgData = "";
            }

            this.MsgData = this.MsgData.Trim();

            // Host-side logic for data transfer after sending ENQ
            if (this.isTransfer)
            {
                if (text == "06") // Received ACK, send next frame or EOT
                {
                    if (this.sendData.Split(new char[] { '\n' }).Length == this.strIndex)
                    {
                        // All frames sent, send EOT (04)
                        GlobalData.DisplayDataReading(Util.HexString2Ascii("04"));
                        byte[] array2 = Util.HexStringToByteArray("04");
                        this.Prefix = 1;
                        this.strIndex = 0;
                        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("04"));
                        this.port.Write(array2, 0, array2.Length);
                        this.isTransfer = false;
                        this.sendData = "";
                    }
                    else
                    {
                        // Send next data frame
                        string text2 = this.Prefix + this.sendData.Split(new char[] { '\n' })[this.strIndex];
                        this.Prefix++;
                        if (this.Prefix > 7)
                        {
                            this.Prefix = 0;
                        }
                        this.strIndex++;
                        text2 = string.Concat(new string[]
                        {
                            Convert.ToChar(2).ToString(), // STX
                            text2,
                            Convert.ToChar(3).ToString(), // ETX
                            Util.computeCheckSum(Convert.ToChar(2).ToString() + text2 + Convert.ToChar(3).ToString()),
                            "\r\n" // CR + LF
                        });
                        GlobalData.DisplayDataReading(text2);
                        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + text2);
                        byte[] array2 = Encoding.ASCII.GetBytes(text2);
                        this.port.Write(array2, 0, array2.Length);
                    }
                }
                else
                {
                    // Received something other than ACK, terminate transfer with EOT (04)
                    byte[] array2 = Util.HexStringToByteArray("04");
                    this.port.Write(array2, 0, array2.Length);
                    this.isTransfer = false;
                    this.sendData = "";
                    this.Prefix = 1;
                }
            }

            // Process fully received message block (ENQ...EOT)
            if (!this.MsgData.StartsWith("05"))
            {
                this.MsgData = "";
                this.msg = "";
            }
            if (this.MsgData.StartsWith("05") && this.MsgData.EndsWith("04"))
            {
                new DataLog
                {
                    strPrefix = "Hex"
                }.GeneralLog(this.MsgData);
                GlobalData.DisplayData(Util.HexString2Ascii(this.MsgData));
                this.Insert(this.MsgData);
                this.msg = "";
            }
        }
    }

    public void Insert(string Data)
    {
        try
        {
            this.MsgData = "";
            // Remove ENQ (05) and EOT (04) from the hex data
            Data = Data.Replace("05", "").Replace("04", "").Trim();
            // Convert remaining hex message frames to ASCII
            Data = Util.HexString2Ascii(Data);

            // Split by CR/LF (\r\n)
            string[] array = Regex.Split(Data, "\r\n");

            // Reassemble message content without prefix, STX, ETX, and Checksum
            Data = "";
            for (int i = 0; i < array.Length - 1; i++)
            {
                // Each frame: [Prefix][STX]Data[ETX][Checksum][CR][LF]
                // Frame content is between index 2 (after Prefix and STX) and length-5 (before ETX, Checksum, CR, LF)
                Data += array[i].Substring(2, array[i].Length - 5);
            }

            // Split the combined message into individual lines based on CR (\r)
            array = Data.Split(new char[] { '\r' });

            string text = ""; // LabNo/Sample ID holder
            Mac_Observation mac_Observation = new Mac_Observation();

            for (int i = 0; i < array.Length; i++)
            {
                if (array[i].StartsWith("O|")) // Order/Sample record
                {
                    text = array[i].Split(new char[] { '|' })[2].Trim();
                }
                else if (array[i].StartsWith("R|") && array[i].Split(new char[] { '|' })[2].EndsWith("F")) // Result record
                {
                    string date = "";
                    try
                    {
                        date = array[i].Split(new char[] { '|' })[12].Trim();
                        if (string.IsNullOrEmpty(date))
                            date = DateTime.Now.ToString("yyyyMMddHHmmss");
                    }
                    catch (Exception p)
                    {
                        GlobalData.DisplayData(p.Message);
                        date = DateTime.Now.ToString("yyyyMMddHHmmss");
                    }
                 

                    // Parse Test ID from R| field 2 (e.g., |^ID^3^TestName/123|)
                    string str = array[i].Split(new char[] { '|' })[2].Split(new char[] { '^' })[3].Split(new char[] { '/' })[0].Trim();
                    // Parse Reading from R| field 3
                    string reading = array[i].Split(new char[] { '|' })[3].Split(new char[] { '/' })[0].Trim();

                    mac_Observation.LabNo = text;
                    mac_Observation.Machine = this.Machine;
                    mac_Observation.Param = this.Machine + "_" + str;
                    mac_Observation.Suffix = "";
                    mac_Observation.Reading = reading;
                    mac_Observation.dtentry = date;
                    mac_Observation.Modelno = Util.getApp("ModelNo");
                    mac_Observation.RunningMachineId = Util.getApp("RuningMachineid");



                    mac_Observation.AddRecord();
                }
                else if (array[i].StartsWith("Q|")) // Query record - usually requests patient/order info
                {
                    // RequestCode is typically in field 2, sub-field 2 (e.g., |1^SampleID|)
                    text = array[i].Split(new char[]
                    {
                        '|'
                    })[2].Split(new char[]
                    {
                        '^'
                    })[1].Trim();
                    this.SendMachineParam(text);
                    break;
                }
            }
            // Commit all collected results to the database
            if (mac_Observation.dtRecord.Rows.Count > 0)
            {
                mac_Observation.Insert();
                mac_Observation.dtRecord.Clear();
            }
        }
        catch (Exception ex)
        {
            new DataLog
            {
                strPrefix = "Error"
            }.GeneralLog(ex.GetBaseException().ToString());
        }
    }

    public void SendMachineParam(string RequestCode)
    {
        try
        {
            this._RequestCode = RequestCode;
            DataTable order = GlobalData.getOrder(RequestCode);
            StringBuilder stringBuilder = new StringBuilder(); // Final message builder
            StringBuilder stringBuilder2 = new StringBuilder(); // Test list builder (for 'O' records)
            StringBuilder stringBuilder3 = new StringBuilder(); // P and O records builder

            string Pname = "";
            string PatientID = "";
            int num = 1; // Order record sequence number

            for (int i = 0; i < order.Rows.Count; i++)
            {
                // Build the list of assays for the 'O' record
                stringBuilder2.Append("^^^" + order.Rows[i]["AssayNo"].ToString() + "\\");

                // Safety check (original code logic)
                if (stringBuilder2.ToString() == "^^^")
                {
                    stringBuilder2.Append("^^^0");
                }

                // Group tests into 'O' records (max 10 tests per record based on i % 10 == 0 logic)
                if (i > 0 || order.Rows.Count - 1 == i)
                {
                    if (i % 10 == 0 || order.Rows.Count - 1 == i)
                    {
                        // Append Order (O) record
                        stringBuilder3.Append(string.Concat(new object[]
                        {
                        "O|",num,"|",RequestCode,"||",stringBuilder2.ToString().Trim(new char[]{'\\'}),
                        "|||",DateTime.Now.AddHours(-2.0).ToString("yyyyMMddHHmmss"),"||||A|Hep|lipemic||serum||||||||||Q\r\n"
                        }));
                        num++;
                        stringBuilder2 = new StringBuilder(); // Reset test list for next 'O' record
                    }
                }
                Pname = order.Rows[i]["Pname"].ToString().Replace(" ", "");
                PatientID = order.Rows[i]["PatientID"].ToString();
                // These variables are loaded but not used in the message construction (original logic)
                string text3 = order.Rows[i]["Age"].ToString();
                string text4 = order.Rows[i]["Gender"].ToString();
            }

            if (stringBuilder3.ToString() == "") // No tests found (Negative response)
            {
                stringBuilder = new StringBuilder();
                stringBuilder.Append("H|\\^&||||||||||P|1\r\n"); // Header
                stringBuilder.Append("L|1|N\r"); // Terminator with 'N' (No information available)
            }
            else // Tests found (Positive response)
            {
                stringBuilder = new StringBuilder();
                stringBuilder.Append("H|\\^&||||||||||P|1\r\n"); // Header
                // Patient (P) record
                stringBuilder.Append(string.Concat(new string[]
                {
                    "P|1|",RequestCode,"|",RequestCode,"|",PatientID,"|",Pname,"||19500522||||||||||||||||||\r\n" // Note: Birthdate is hardcoded as 19500522
                }));
                stringBuilder.Append(stringBuilder3.ToString()); // Add all 'O' records
                stringBuilder.Append("L|1|N\r"); // Terminator with 'N' (Normal, end of response)
            }

            this.sendData = stringBuilder.ToString();

            // Log the order message
            new DataLog
            {
                strPrefix = "Order"
            }.GeneralLog(this.sendData);

            // Initiate the data transfer process
            this.Prefix = 1;
            this.isTransfer = true;
            GlobalData.DisplayDataReading(Util.HexString2Ascii("05"));
            byte[] array = Util.HexStringToByteArray("05");
            this.port.Write(array, 0, array.Length); // Send ENQ (05)
            this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("05"));
        }
        catch (Exception ra)
        {
            GlobalData.DisplayDataReading(ra.Message);
        }
    }

    private void SendACK()
    {
        // Send ACK (06)
        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("06"));
        byte[] array = Util.HexStringToByteArray("06");
        this.port.Write(array, 0, array.Length);
    }
}