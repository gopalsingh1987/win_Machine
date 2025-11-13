using System;
using System.Collections.Generic;
using System.Text;
using System.Net.Sockets;
using System.Threading;
using System.Net;
using MySql.Data.MySqlClient;
using System.Data;
using System.IO;

public class LAN_ARCHITECT
{
    private TcpListener tcpListener;
    private Thread listenThread;
    DataLog dl = new DataLog();
    ASCIIEncoding encoder = new ASCIIEncoding();
    int _seq = 0;
    string MachineID = "";
    string testname = "";
    string code = "";

    public void load()
    {
        try
        {
            MachineID = Util.getApp("Machine");
            this.tcpListener = new TcpListener(IPAddress.Any, Util.GetInt(Util.getApp("PortNo")));
            this.listenThread = new Thread(new ThreadStart(ListenForClients));
            this.listenThread.Start();

            dl.GeneralLog("HL7 Server (Port No." + Util.GetInt(Util.getApp("PortNo")) + ") : " + DateTime.Now.ToString());
        }
        catch (Exception ex)
        {
            dl.GeneralLog(ex.Message);
            throw (ex);
        }
    }

    private void ListenForClients()
    {
        this.tcpListener.Start();
        while (true)
        {
            TcpClient client = this.tcpListener.AcceptTcpClient();
            Thread clientThread = new Thread(new ParameterizedThreadStart(HandleClientComm));
            clientThread.Start(client);
        }
    }

    private void HandleClientComm(object client)
    {
        TcpClient tcpClient = (TcpClient)client;
        NetworkStream clientStream = tcpClient.GetStream();
        string Rec_Message = "";
        byte[] message = new byte[4096];
        int bytesRead;

        while (true)
        {
            bytesRead = 0;
            try
            {
                bytesRead = clientStream.Read(message, 0, 4096);
            }
            catch
            {
                break;
            }

            if (bytesRead == 0)
                break;

            System.Diagnostics.Debug.WriteLine(encoder.GetString(message, 0, bytesRead));
            processMultipleOrder(message, clientStream, tcpClient);

            message = new byte[4096];
            DataLog DL = new DataLog();
            DL.strPrefix = "EX";
            DL.GeneralLog(Rec_Message + "\n\n\n");
            bytesRead = 0;
            Rec_Message = "";
        }
    }

    private void processMultipleOrder(byte[] message, NetworkStream clientStream, TcpClient tcpClient)
    {
        int k = message.Length;
        string temp = "";
        for (int j = 0; j < k; j++)
        {
            if (Convert.ToChar(message[j]) == '\v')
                temp = "";
            else if (Convert.ToChar(message[j]) == '\u001c')
            {
                saveMessage(temp, clientStream, tcpClient);
                temp = "";
            }
            else
                temp += Convert.ToChar(message[j]).ToString();
        }
    }

    private void saveMessage(string Rec_Message, NetworkStream clientStream, TcpClient tcpClient)
    {
        try
        {
            GlobalData.DisplayData(Rec_Message.Trim());
            HL7_Parser objParse = new HL7_Parser(Rec_Message);

            string ackmessage = "";
            string machinename = "";
            string lisname = "";

            machinename = objParse.getMessageSegment("MSH", 2);
            lisname = objParse.getMessageSegment("MSH", 3);
            ackmessage = objParse.getMessageSegment("MSH", 9);

            Mac_Observation objMac = new Mac_Observation();
            string mshEvent = objParse.getMessageSegment("MSH", 8);

            // Universal ACK sender
            void SendAck(string ackType)
            {
                string hl7Ack = " MSH|^~\\&|" + machinename + "|" + lisname + "|||" +DateTime.Now.ToString("yyyyMMddHHmmss") + "||" + ackType + "|" +
                                Guid.NewGuid().ToString() + "|P|2.5.1||||||UNICODE UTF-8" + Convert.ToChar(13) +
                                " MSA|AA|" + ackmessage + Convert.ToChar(13);
                GlobalData.DisplayDataReading(hl7Ack);
                hl7Ack = Convert.ToChar(11) + hl7Ack + Convert.ToChar(28) + Convert.ToChar(13);
                byte[] buffer = encoder.GetBytes(hl7Ack);
                clientStream.Write(buffer, 0, buffer.Length);
                clientStream.Flush();
            }

            // Different message types handling
            if (mshEvent == "OUL^R24^OUL_R24") SendAck("ACK^R24^ACK");
            else if (mshEvent == "NMD^N02^NMD_N02") SendAck("ACK^N02^ACK");
            else if (mshEvent == "LSU^U12^LSU_U12") SendAck("ACK^U12^ACK");
            else if (mshEvent == "ESU^U01^ESU_U01") SendAck("ACK^U01^ACK");
            else if (mshEvent == "ESR^U02^ESR_U02") SendAck("ACK^U02^ACK");
            else if (mshEvent == "INU^U06^INU_U06") SendAck("ACK^U06^ACK");
            else if (mshEvent == "INU^U05^INU_U05") SendAck("ACK^U05^ACK");
            else if (mshEvent == "INR^U06^INR_U06") SendAck("ACK^U06^ACK");
            else if (mshEvent == "EAN^U09^EAN_U09") SendAck("ACK^U09^ACK");
            else if (mshEvent == "QBP^ZIC^QBP_Q11") SendAck("RSP^ZIC^RSP_K11");

            // ---------------------- OUL^R22 (Result Message) -------------------------
            if (mshEvent == "OUL^R22^OUL_R22")
            {
                string[] str_Oru = Rec_Message.Split('\r');

                for (int i = 0; i < str_Oru.Length - 1; i++)
                {
                    if (str_Oru[i].StartsWith("SPM"))
                    {
                        objMac.LabNo = str_Oru[i].Split('|')[2].Trim();
                    }

                    if (str_Oru[i].StartsWith("OBX"))
                    {
                        code = str_Oru[i].Split('|')[3].Split('^')[0].Split('&')[0].Trim();
                        testname = str_Oru[i].Split('|')[5].Trim();
                        string check = str_Oru[i].Split('|')[3].Split('^')[0].Split('&')[2].Trim();

                        string date = "";
                        try
                        {
                            date = str_Oru[i].Split('|')[12].Trim();
                            if (string.IsNullOrEmpty(date))
                                date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }
                        catch (Exception p)
                        {
                            GlobalData.DisplayData(p.Message);
                            date = DateTime.Now.ToString("yyyyMMddHHmmss");
                        }


                        objMac.Param = this.MachineID + "_" + code;
                        objMac.Machine = this.MachineID;
                        objMac.Reading = testname;
                        objMac.Modelno = Util.getApp("ModelNo");
                        objMac.RunningMachineId = Util.getApp("RuningMachineid");
                        objMac.dtentry = date;
                        if (check == "F")
                        {
                            objMac.AddRecord();
                        }
                    }
                }

                if (objMac.dtRecord.Rows.Count > 0)
                    objMac.Insert();

                SendAck("ACK^R22^ACK");
            }

            // ---------------------- QBP^ZOS (Order Request) --------------------------
            else if (mshEvent == "QBP^ZOS^QBP_Q11")
            {
                string ackmessage1 = "";
                string SampleID = "";
                string sample = "";
                sample = objParse.getMessageSegment("QPD", 2);
                SampleID = objParse.getMessageSegment("QPD", 3);
                ackmessage1 = objParse.getMessageSegment("MSH", 9);

                DataTable dtRecord = Util_local.getDT("CALL select_MachineOrder('" + MachineID + "','" + SampleID + "','')");
                string pname = "";
                for (int i = 0; i < dtRecord.Rows.Count; i++)
                {
                    pname = dtRecord.Rows[i]["Pname"].ToString().Trim();
                }

                StringBuilder sb = new StringBuilder();
                sb.Append("MSH|^~\\&|" + machinename + "|" + lisname + "|||" + DateTime.Now.ToString("yyyyMMddHHmmss") +"||RSP^ZOS^RSP_K11|" + Guid.NewGuid().ToString() + "|P|2.5.1||||||UNICODE UTF-8" + Convert.ToChar(13));
                sb.Append("MSA|AA|" + ackmessage1 + Convert.ToChar(13));
                sb.Append("QAK|" + sample + "|OK|ZOS^Order for Specimen^" + MachineID + Convert.ToChar(13));
                sb.Append("QPD|ZOS^Order for Specimen^" + MachineID + "|" + sample + "|" + SampleID + Convert.ToChar(13));
                sb.Append("SPM|1|" + SampleID + "|||||||||P" + Convert.ToChar(13));
                sb.Append("PID|1||" + SampleID + "||^" + pname + "^|||" + Convert.ToChar(13));
                sb.Append("PV1|1|N|||||" + Convert.ToChar(13));

                int msg_counter = 1;
                foreach (DataRow dr in dtRecord.Rows)
                {
                    sb.Append("ORC|NW" + Convert.ToChar(13));
                    sb.Append("TQ1|" + msg_counter + "||||||||S" + Convert.ToChar(13));
                    sb.Append("OBR|" + msg_counter + "|||" + dr["AssayNo"].ToString() + "^^" + MachineID + "|||||||A" + Convert.ToChar(13));
                    sb.Append("NTE|" + msg_counter + "||Order Comment" + Convert.ToChar(13));
                    msg_counter++;
                }

                GlobalData.DisplayDataReading(sb.ToString());

                string hl7Ack = Convert.ToChar(11) + sb.ToString() + Convert.ToChar(28) + Convert.ToChar(13);
                byte[] buffer = encoder.GetBytes(hl7Ack);
                clientStream.Write(buffer, 0, buffer.Length);
                clientStream.Flush();
            }
        }
        catch (Exception ex)
        {
            GlobalData.DisplayDataReading(ex.Message);
        }
    }

    public void closeCon()
    {
        listenThread.Abort();
        tcpListener.Stop();
    }

    private void WriteMessagetoFile(string message, string filename)
    {
        try
        {
            LogInformation("Received message. Saving to file " + filename);
            StreamWriter file = new StreamWriter(filename);
            file.Write(message);
            file.Close();
        }
        catch (Exception e)
        {
            LogWarning("Failed to write file " + filename);
            LogWarning(e.Message);
        }
    }

    private void LogInformation(string message)
    {
        Console.WriteLine(DateTime.Now + ": " + message);
    }

    private void LogWarning(string message)
    {
        Console.ForegroundColor = ConsoleColor.Yellow;
        Console.WriteLine("WARNING: " + message);
        Console.ResetColor();
    }
}
