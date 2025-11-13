using System;
using System.ComponentModel;
using System.Configuration;
using System.Data;
using System.IO; 
using System.IO.Ports;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Text.RegularExpressions;
using System.Timers;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;

public class RS232_EM200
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
    private DataLog dlMsgLog = new DataLog();
    private BackgroundWorker bwWork = new BackgroundWorker();
    private Timer connectionTimer = new Timer(); // Renamed for clarity

    public void load()
    {
        this.Machine = Util.getApp("Machine");
        this.dlMsgLog.strPrefix = "Trace";
        GlobalData.DtrEnable = true;
        // Try to open port initially
        try
        {
            GlobalData.OpenPort();
            this.port = GlobalData.comPort;
            this.port.DataReceived += new SerialDataReceivedEventHandler(this.port_DataReceived);
        }
        catch (Exception ex)
        {
            this.dlMsgLog.GeneralLog("Initial port opening failed: " + ex.Message);
        }

        // Timer for periodic status check and ENQ sending (Handshake Re-initiation)
        connectionTimer.Interval = (double)Util.GetInt(Util.getApp("SyncInterval")); // Get interval from config
        connectionTimer.Elapsed += new ElapsedEventHandler(this.time_Elapsed);
        connectionTimer.Enabled = true;
        connectionTimer.Start();

        this.bwWork.DoWork += new DoWorkEventHandler(this.bwWork_DoWork);
    }

    private void bwWork_DoWork(object sender, DoWorkEventArgs e)
    {
        // Check if the machine is disconnected and attempt to re-establish the connection.
        // We only send ENQ if no data is currently queued or being received.
        if (this.sendData.Length == 0 && this.msg.Trim() == "")
        {
            if (this.port == null || !this.port.IsOpen)
            {
                this.dlMsgLog.GeneralLog("Port not open. Attempting to re-open port...");
                try
                {
                    // Re-open port via GlobalData. Assuming GlobalData handles setup.
                    GlobalData.OpenPort();
                    this.port = GlobalData.comPort;
                    this.dlMsgLog.GeneralLog("Port re-opened successfully.");
                }
                catch (Exception ex)
                {
                    this.dlMsgLog.GeneralLog("Error during port re-opening attempt: " + ex.Message);
                    return; 
                }
            }
            if (this.port.IsOpen)
            {
                this.SendEnq();
            }
        }
    }

    private void time_Elapsed(object sender, ElapsedEventArgs e)
    {
        // Run the background work on a timer
        if (!this.bwWork.IsBusy)
        {
            this.bwWork.RunWorkerAsync();
        }
    }

    private void port_DataReceived(object sender, SerialDataReceivedEventArgs e)
    {
        try
        {
            if (this.port.IsOpen)
            {
                int bytes = this.port.BytesToRead;
                byte[] buffer = new byte[bytes];
                this.port.Read(buffer, 0, bytes);
                string rec_msg = Util.ByteArrayToHexString(buffer).Trim();
                this.msg = this.msg.Trim() + " " + rec_msg.Trim();
                this.msg = this.msg.Trim();
                GlobalData.DisplayData(rec_msg);
                GlobalData.DisplayDataReading(Util.HexString2Ascii(rec_msg));
                this.dlMsgLog.GeneralLog("Machine:".PadLeft(15, ' ') + Util.HexString2Ascii(rec_msg));

                // --- Existing message processing logic ---

                if (rec_msg == "05") // ENQ
                {
                    this.MsgData = this.MsgData + " " + this.msg;
                    this.msg = "";
                    this.SendACK();
                    rec_msg = "";
                }
                else
                {
                    if (this.msg.StartsWith("02") && this.msg.EndsWith("0D 0A")) // STX...ETX/ETB...CRLF
                    {
                        this.MsgData = this.MsgData + " " + this.msg;
                        this.msg = "";
                        this.SendACK();
                        rec_msg = "";
                    }
                    else
                    {
                        if (this.msg.StartsWith("04")) // EOT
                        {
                            this.MsgData = this.MsgData + " " + this.msg;
                            this.msg = "";
                            rec_msg = "";
                            
                        }
                        else
                        {
                            if (this.msg.Contains("06")) // ACK
                            {
                                this.msg = "";
                                this.MsgData = "";
                            }
                        }
                    }
                }
                this.MsgData = this.MsgData.Trim();

                // --- Existing data transfer logic ---

                if (this.isTransfer)
                {
                    if (rec_msg == "06") // ACK received, send next frame or EOT
                    {
                        if (this.sendData.Length == 0)
                        {
                            // Send EOT (04)
                            GlobalData.DisplayDataReading(Util.HexString2Ascii("04"));
                            byte[] data = Util.HexStringToByteArray("04");
                            this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("04"));
                            this.port.Write(data, 0, data.Length);
                            this.isTransfer = false;
                            rec_msg = "";
                        }
                        else
                        {
                            // Send next frame (STX-Prefix-Data-ETX/ETB-Checksum-CRLF)
                            string MsgFrame;
                            if (this.sendData.Length > 1024)
                            {
                                MsgFrame = this.Prefix + this.sendData.Substring(0, 1024);
                                this.Prefix++;
                                if (this.Prefix > 7) this.Prefix = 0;

                                string remainingData = this.sendData.Substring(1024);
                                this.sendData = remainingData; // Update remaining data

                                MsgFrame = string.Concat(new string[]
                                {
                                    Convert.ToChar(2).ToString(), // STX
                                    MsgFrame,
                                    Convert.ToChar(23).ToString(), // ETB
                                    Util.computeCheckSum(Convert.ToChar(2).ToString() + MsgFrame + Convert.ToChar(23).ToString()),
                                    "\r\n"
                                });
                            }
                            else
                            {
                                MsgFrame = this.Prefix + this.sendData;
                                this.Prefix++;
                                if (this.Prefix > 7) this.Prefix = 0;

                                MsgFrame = string.Concat(new string[]
                                {
                                    Convert.ToChar(2).ToString(), // STX
                                    MsgFrame,
                                    Convert.ToChar(3).ToString(), // ETX
                                    Util.computeCheckSum(Convert.ToChar(2).ToString() + MsgFrame + Convert.ToChar(3).ToString()),
                                    "\r\n"
                                });
                                this.sendData = ""; // Clear remaining data
                            }

                            this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + MsgFrame.Replace("\r\n", "[CRLF]"));
                            GlobalData.DisplayDataReading(MsgFrame.Replace("\r\n", "[CRLF]"));
                            byte[] data = Encoding.ASCII.GetBytes(MsgFrame);
                            this.port.Write(data, 0, data.Length);
                        }
                    }
                    else 
                    {
                        // Send EOT (04) to abort transfer
                        byte[] data = Util.HexStringToByteArray("04");
                        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("04") + " (Transfer aborted)");
                        this.port.Write(data, 0, data.Length);
                        this.isTransfer = false;
                        this.sendData = "";
                        this.Prefix = 1;
                    }
                }
                else 
                {
                    
                }

                // --- Existing message complete processing logic ---

                if (!this.MsgData.StartsWith("05"))
                {
                    this.MsgData = "";
                    this.msg = "";
                    rec_msg = "";
                }

                // Final Check: If message starts with ENQ (05) and ends with EOT (04)
                if (MsgData.StartsWith("05") && MsgData.EndsWith("04"))
                {
                    GlobalData.DisplayData("HI..");
                    Insert(this.MsgData);
                    this.msg = "";
                    this.MsgData = "";
                    rec_msg = "";
                }
            }
        }
        catch (IOException ioEx)
        {
            // Handle loss of connection (most common error on machine restart)
            this.dlMsgLog.GeneralLog("IO Error (Likely Disconnected): " + ioEx.Message);
            SafeClosePort();
        }
        catch (InvalidOperationException opEx)
        {
            // Handle error if port is not open but somehow event fired
            this.dlMsgLog.GeneralLog("Operation Error (Port closed unexpectedly): " + opEx.Message);
            SafeClosePort();
        }
        catch (Exception ex)
        {
            // Catch all other unexpected errors
            this.dlMsgLog.GeneralLog("Unexpected Error in DataReceived: " + ex.Message);
        }
    }

    // Helper function to safely close the port
    private void SafeClosePort()
    {
        try
        {
            if (this.port != null && this.port.IsOpen)
            {
                // Unsubscribe to avoid event firing during closing
                this.port.DataReceived -= new SerialDataReceivedEventHandler(this.port_DataReceived);
                this.port.Close();
                this.dlMsgLog.GeneralLog("Port safely closed after error. Reconnection will be attempted by timer.");
            }
        }
        catch (Exception closeEx)
        {
            this.dlMsgLog.GeneralLog("Error during forced port closure: " + closeEx.Message);
        }
    }


    // --- Existing Insert method (Logic untouched) ---
    public void Insert(string Data)
    {
        try
        {

            this.msg = "";
            this.MsgData = "";
            Data = Data.Replace("05", "").Replace("04", "").Trim();
            Data = Util.HexString2Ascii(Data);

            string[] lines = Regex.Split(Data, "\r\n");
            Data = "";
            for (int i = 0; i < lines.Length - 1; i++)
            {
                Data += lines[i].Substring(2, lines[i].Length - 5);
            }
            lines = Data.Split(new char[]
            {
                '\r'
            });
            string LabNo = "";
            Mac_Observation objObservation = new Mac_Observation();
            for (int i = 0; i < lines.Length - 1; i++)
            {
                if (lines[i].StartsWith("O|"))
                {
                    LabNo = lines[i].Split('|')[2].Trim();
                }
                else
                {
                    if (lines[i].StartsWith("R|"))
                    {
                        string Param = lines[i].Split('|')[2].Split('^')[3].Trim();
                        string Reading = lines[i].Split('|')[3].Trim();
                        string date = "";
                        try
                        {
                            date = lines[i].Split('|')[12].Trim();
                            if (string.IsNullOrEmpty(date))
                                date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }
                        catch (Exception p)
                        {
                            GlobalData.DisplayData(p.Message);
                            date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }





                        objObservation.LabNo = LabNo;
                        objObservation.Machine = this.Machine;
                        objObservation.Param = this.Machine + "_" + Param;
                        objObservation.Suffix = "";
                        objObservation.Reading = Reading;
                        objObservation.Modelno = Util.getApp("ModelNo");
                        objObservation.RunningMachineId = Util.getApp("RuningMachineid");
                        objObservation.dtentry = date;



                        objObservation.AddRecord();
                    }
                    else
                    {
                        if (lines[i].StartsWith("Q|"))
                        {
                            LabNo = lines[i].Split('|')[2].Split('^')[1].Trim();
                            this.sendMachineParam(LabNo.Trim());
                            break;
                        }
                    }
                }
            }
            if (objObservation.dtRecord.Rows.Count > 0)
            {
                objObservation.Insert();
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

    // --- Existing sendMachineParam method (Logic untouched) ---
    public void sendMachineParam(string RequestCode)
    {
        GlobalData.DisplayDataReading("labno:" + RequestCode);
        this._RequestCode = RequestCode;
        DataTable dt = Util_local.getDT("CALL select_MachineOrder('" + Machine + "','" + RequestCode + "','')");
        StringBuilder sbHash = new StringBuilder();
        StringBuilder sb = new StringBuilder();
        string pname = "";
        string PatientID = "";
        string Age = "";
        string Gender = "";
        string sampletype = "";
        if (dt.Rows.Count > 0)
        {

            

            // Sample type logic
            sampletype = GetSampleType(RequestCode);

            // Build assay list (sb) and patient demographics (pname, PatientID, etc. - currently empty)
            for (int i = 0; i < dt.Rows.Count; i++)
            {
                if (dt.Rows.Count - 1 != i)
                {
                    sb.Append("^^^" + dt.Rows[i]["AssayNo"].ToString() + "`");
                }
                else
                {
                    sb.Append("^^^" + dt.Rows[i]["AssayNo"].ToString());
                }

            }

            // Build ASTM message frames
            sbHash.Append(@"H|`^&||||||||||P|E 1394-97|" + DateTime.Now.ToString("yyyyMMddHHmmss") + "\r");
            sbHash.Append("P|1|" + PatientID + "|" + RequestCode + "||" + pname.Trim().Replace(" ", "") + "|||U||||||||||||||||||||||||||" + "\r");
            sbHash.Append("O|1|" + RequestCode + "||" + sb.ToString() + "|R||||||A||||" + sampletype + "||||||||||O|||||" + "\r");
            sbHash.Append("C|1|L|" + pname.Trim() + "^" + PatientID + "^" + Age + "^" + Gender + "^|G" + "\r");
            sbHash.Append("L|1|N\r");

            this.sendData = sbHash.ToString();
            new DataLog
            {
                strPrefix = "Order"
            }.GeneralLog(this.sendData);

            this.Prefix = 1;
            this.isTransfer = true;
        }
        else
        {
            sbHash.Append(@"H|`^&||||||||||P|E 1394-97|" + DateTime.Now.ToString("yyyyMMddHHmmss") + "\r");
            sbHash.Append("O|1|" + RequestCode + "|||R||||||A||||||||||||||O|||||" + "\r");
            sbHash.Append("C|1|L|^|G" + "\r");
            sbHash.Append("L|1|I\r");


            this.sendData = sbHash.ToString();
            new DataLog
            {
                strPrefix = "NoOrder"
            }.GeneralLog(this.sendData);

            this.Prefix = 1;
            this.isTransfer = true;
        }
            // Send ENQ (05) to initiate Host -> Machine transfer
            GlobalData.DisplayDataReading(Util.HexString2Ascii("05"));
        byte[] data = Util.HexStringToByteArray("05");
        this.port.Write(data, 0, data.Length);
        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("05"));
    }

    // --- Existing control character methods (Logic untouched) ---
    private void SendACK()
    {
        this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("06"));
        byte[] data = Util.HexStringToByteArray("06");
        this.port.Write(data, 0, data.Length);
    }


    private string GetSampleType(string requestCode)
    {
        string map = ConfigurationManager.AppSettings["SampleMap"];
        if (string.IsNullOrEmpty(map) || string.IsNullOrEmpty(requestCode))
            return "SERUM";

        // Normalize for case-insensitive comparison
        requestCode = requestCode.Trim().ToUpper();
        string[] mappings = map.Split(',');

        foreach (string pair in mappings)
        {
            string[] kv = pair.Split(':');
            if (kv.Length != 2) continue;

            string suffix = kv[0].Trim().ToUpper();
            string sampleType = kv[1].Trim();

            if (suffix != "DEFAULT" && requestCode.EndsWith(suffix))
                return sampleType;
        }

        // Fallback to default
        string def = mappings.FirstOrDefault(x => x.StartsWith("DEFAULT:", StringComparison.OrdinalIgnoreCase));
        return def?.Split(':')[1] ?? "SERUM";
    }


    private void SendEnq()
    {
        // Only send ENQ if the port is open to avoid exceptions
        if (this.port.IsOpen)
        {
            this.dlMsgLog.GeneralLog("Host:".PadLeft(15, ' ') + Util.HexString2Ascii("05"));
            byte[] data = Util.HexStringToByteArray("05");
            this.port.Write(data, 0, data.Length);
        }
    }
}