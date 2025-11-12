using DataServer;
using DataServer.Machine;
using MySql.Data.MySqlClient;
using Newtonsoft.Json;
using System;
using System.Data;
using System.IO;
using System.Net;
using System.Text;

public class Mac_Observation
{
    private string _LabNo = "";
    private string _Machine = "";
    private string _Param = "";
    private string _Reading = "";
    private string _PatientName = "";
    private string _PatientId = "";
    private string _Suffix = "";
    private string _Result = "";
    private string _dtentry = "";

    private DataTable qcdatatable;
    private DataTable QC_update_datatable;
    private DataLog qclog;

    private MySqlConnection _objCon;
    private MySqlTransaction _objTrans;
    private bool IsLocalConn = true;

    public DataTable dtRecord;

    public DataTable qcdatatableproperty
    {
        get { return this.qcdatatable; }
        set { this.qcdatatable = value; }
    }

    public virtual string LabNo { get => _LabNo; set => _LabNo = value; }
    public virtual string Machine { get => _Machine; set => _Machine = value; }
    public virtual string Param { get => _Param; set => _Param = value; }
    public virtual string Reading { get => _Reading; set => _Reading = value; }
    public virtual string PatientName { get => _PatientName; set => _PatientName = value; }
    public virtual string PatientId { get => _PatientId; set => _PatientId = value; }
    public virtual string Suffix { get => _Suffix; set => _Suffix = value; }
    public virtual string Result { get => _Result; set => _Result = value; }
    public virtual string dtentry { get => _dtentry; set => _dtentry = value; }

    public virtual MySqlTransaction objTrans
    {
        get { return _objTrans; }
        set { _objTrans = value; IsLocalConn = false; }
    }

    public Mac_Observation()
    {
        try
        {
            _objCon = Util.GetMySqlCon();
        }
        catch (Exception ex)
        {
            new DataLog().GeneralLog("Mac_Observation Init Error: " + ex.Message);
        }

        // Initialize Result DataTable
        dtRecord = new DataTable();
        dtRecord.Columns.Add("LabNo");
        dtRecord.Columns.Add("Machine");
        dtRecord.Columns.Add("Param");
        dtRecord.Columns.Add("Suffix");
        dtRecord.Columns.Add("Reading");
        dtRecord.Columns.Add("Result");
        dtRecord.Columns.Add("EntryDate");
        dtRecord.AcceptChanges();

        // QC DataTable
        QC_update_datatable = new DataTable();
        QC_update_datatable.Columns.Add("LabNo");
        QC_update_datatable.Columns.Add("Machine_Id");
        QC_update_datatable.Columns.Add("Machine_ParamID");
        QC_update_datatable.Columns.Add("Reading");
        QC_update_datatable.Columns.Add("EntryDate");
        QC_update_datatable.AcceptChanges();
    }

    public void AddRecord()
    {
        DataRow row = dtRecord.NewRow();
        row["LabNo"] = LabNo;
        row["Machine"] = Machine;
        row["Param"] = Param;
        row["Suffix"] = Suffix;
        row["Reading"] = Reading;
        row["Result"] = Result;
        row["EntryDate"] = dtentry;
        dtRecord.Rows.Add(row);
        dtRecord.AcceptChanges();
    }

    public void Insert()
    {
        DataLog log = new DataLog();
        dtRecord = log.Read_ResultLog(dtRecord).Copy();
        log.Write_ResultLog(dtRecord);

        if (dtRecord.Rows.Count == 0) return;

        try
        {
            if (_objCon.State != ConnectionState.Open)
                _objCon.Open();

            GlobalData.DisplayData("Connection Opened (Mac_Observation)");

            string cmdText = "insert_mac_observation_insert";
            using (MySqlCommand cmd = new MySqlCommand(cmdText, _objCon))
            {
                cmd.CommandType = CommandType.StoredProcedure;

                do
                {
                    DataRow dr = dtRecord.Rows[0];
                    if (Util.getApp("QCCheckActivate") == "1")
                        QC_check_barcodeno(_objCon, dr);

                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@_LabNo", dr["LabNo"]);
                    cmd.Parameters.AddWithValue("@_MachineID", dr["Machine"]);
                    cmd.Parameters.AddWithValue("@_Machine_Param", dr["Param"]);
                    cmd.Parameters.AddWithValue("@_Suffix", dr["Suffix"]);
                    cmd.Parameters.AddWithValue("@_Reading", dr["Reading"]);
                    cmd.Parameters.AddWithValue("@_Result", dr["Result"]);
                    cmd.Parameters.AddWithValue("@_dtentry", dr["EntryDate"]);

                    cmd.ExecuteNonQuery();

                    log.Sync_Log(dr);
                    dr.Delete();
                    dtRecord.AcceptChanges();

                } while (dtRecord.Rows.Count > 0);
            }
        }
        catch (Exception ex)
        {
            log.GeneralLog("Insert Error (Mac_Observation): " + ex.Message);
        }
        finally
        {
            log.Write_ResultLog(dtRecord);
            if (_objCon.State == ConnectionState.Open)
                _objCon.Close();
        }

        // Send QC data (if available)
        if (QC_update_datatable.Rows.Count > 0)
        {
            string json = JsonConvert.SerializeObject(QC_update_datatable);
            qclog = new DataLog { strPrefix = "QC_Json_data" };
            qclog.GeneralLog(json);
            PushDatareport(json, Util.getApp("QCPuchDataURL"));
        }
    }

    private void QC_check_barcodeno(MySqlConnection con, DataRow dr)
    {
        try
        {
            using (MySqlCommand cmd = new MySqlCommand())
            {
                cmd.CommandType = CommandType.Text;
                cmd.Connection = con;

                string query = $"SELECT COUNT(1) FROM qc_control_centre_mapping WHERE BarcodeNo='{dr["LabNo"]}' AND MachineID='{dr["Machine"]}' AND Assayno='{dr["Param"].ToString().Replace(dr["Machine"].ToString() + "_", "").Trim()}'";
                cmd.CommandText = query;
                int count = Convert.ToInt32(cmd.ExecuteScalar());

                if (count > 0)
                {
                    query = $"SELECT COUNT(1) FROM mac_observation WHERE Labno='{dr["LabNo"]}' AND dtEntry>='{DateTime.Now.AddMinutes(-30):yyyy-MM-dd HH:mm:ss}' AND Machine_paramID='{dr["Param"]}' AND Reading='{dr["Reading"]}'";
                    cmd.CommandText = query;
                    int exists = Util.GetInt(cmd.ExecuteScalar());

                    if (exists == 0)
                    {
                        DataRow newRow = QC_update_datatable.NewRow();
                        newRow["LabNo"] = dr["LabNo"];
                        newRow["Machine_Id"] = dr["Machine"];
                        newRow["Machine_ParamID"] = dr["Param"];
                        newRow["Reading"] = dr["Reading"];
                        newRow["EntryDate"] = dr["EntryDate"];
                        QC_update_datatable.Rows.Add(newRow);
                        QC_update_datatable.AcceptChanges();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            GlobalData.DisplayDataReading("QC_check_barcodeno Error: " + ex.Message);
        }
    }

    private void PushDatareport(string json, string url)
    {
        try
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType.Tls11 | SecurityProtocolType.Tls12);
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Headers.Add("token", "PA29Wf7K2yj8LD20iciP52718E");
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            req.ContentType = "application/json";
            req.ContentLength = bytes.Length;
            req.Method = "POST";

            using (Stream rs = req.GetRequestStream())
                rs.Write(bytes, 0, bytes.Length);

            using (HttpWebResponse res = (HttpWebResponse)req.GetResponse())
            using (StreamReader sr = new StreamReader(res.GetResponseStream()))
            {
                string response = sr.ReadToEnd();
                qclog.GeneralLog("Response: " + response);

                DataTable dt = JsonConvert.DeserializeObject<DataTable>(response);
                qcdatatableproperty = dt;
                QC_update(dt);
                QC_pop_up(dt);
            }
        }
        catch (Exception ex)
        {
            GlobalData.DisplayDataReading("PushDataReport Error: " + ex.Message);
        }
    }

    private void QC_update(DataTable dt)
    {
        // ✅ use separate connection to avoid "already open" error
        using (MySqlConnection con = Util.GetMySqlCon())
        {
            try
            {
                con.Open();
                foreach (DataRow dr in dt.Rows)
                {
                    string query = "";
                    if (dr["LockMachine"].ToString() == "1")
                        query = $"UPDATE mac_machineparam SET QCStatus=0 WHERE machineid='{dr["machine_id"]}' AND Machine_ParamID='{dr["Machine_ParamID"]}'";
                    else if (dr["LockMachine"].ToString() == "0" && dr["ResponseMessage"].ToString() != "Data Not Found")
                        query = $"UPDATE mac_machineparam SET QCStatus=1 WHERE machineid='{dr["machine_id"]}' AND Machine_ParamID='{dr["Machine_ParamID"]}'";

                    if (!string.IsNullOrEmpty(query))
                    {
                        using (MySqlCommand cmd = new MySqlCommand(query, con))
                            cmd.ExecuteNonQuery();
                    }
                }
            }
            catch (Exception ex)
            {
                GlobalData.DisplayDataReading("QC_update Error: " + ex.Message);
            }
        }
    }

    private void QC_pop_up(DataTable dt)
    {
        if (Util.GetInt(Util.getApp("popupactive")) == 1 && dt.Rows.Count > 0)
        {
            GlobalData.txtAsciiData.Invoke(new EventHandler(delegate (object s, EventArgs e)
            {
                W_QC_MessageForm f = new W_QC_MessageForm();
                f.Show();
            }));
        }
    }
}
