using System;
using System.Collections.Generic;
using System.Text;
using MySql.Data.MySqlClient;
using System.Data;
public class Mac_Observation_Vitek
{
    #region All Memory Variables
    //private string _Data = "";
    private string _LabNo = "";
    private string _Machine = "";
    private string _Param = "";
    private string _Reading = "";
    private string _PatientName = "";
    private string _PatientId = "";
    private string _Suffix = "";
    private string _dtrun = "";
    private string _Type = "";
    private string _ParamName = "";
    private string _Interpretation = "";
    private string _ObservationName = "";
    #endregion

    #region All Global Variables

    MySqlConnection _objCon = Util.GetMySqlCon();
    MySqlTransaction _objTrans;
    bool IsLocalConn = true;

    #endregion

    #region Set All Property

    public virtual string LabNo { get { return _LabNo; } set { _LabNo = value; } }
    public virtual string Machine { get { return _Machine; } set { _Machine = value; } }
    public virtual string Param { get { return _Param; } set { _Param = value; } }
    public virtual string Reading { get { return _Reading; } set { _Reading = value; } }
    public virtual string PatientName { get { return _PatientName; } set { _PatientName = value; } }
    public virtual string PatientId { get { return _PatientId; } set { _PatientId = value; } }
    public virtual string Suffix { get { return _Suffix; } set { _Suffix = value; } }
    public virtual string dtrun { get { return _dtrun; } set { _dtrun = value; } }
    public virtual string Type { get { return _Type; } set { _Type = value; } }
    public virtual string ParamName { get { return _ParamName; } set { _ParamName = value; } }
    public virtual string Interpretation { get { return _Interpretation; } set { _Interpretation = value; } }
    public virtual string ObservationName { get { return _ObservationName; } set { _ObservationName = value; } }
    public DataTable dtRecord;

    public virtual MySqlTransaction objTrans
    {
        get { return _objTrans; }
        set
        {
            _objTrans = value;
            IsLocalConn = false;
        }
    }
    #endregion

    public Mac_Observation_Vitek()
    {
        //IN _LabNo VARCHAR(50),IN _MachineID VARCHAR(50),IN _Machine_Param VARCHAR(50),IN _Suffix VARCHAR(50),IN _Reading VARCHAR(600)
        //this._objCon.Open();
        dtRecord = new DataTable();
        dtRecord.Columns.Add("LabNo");
        dtRecord.Columns.Add("Machine");
        dtRecord.Columns.Add("Param");
        dtRecord.Columns.Add("Suffix");
        dtRecord.Columns.Add("Reading");
        dtRecord.Columns.Add("dtrun");
        dtRecord.Columns.Add("Type");
        dtRecord.Columns.Add("ParamName");
        dtRecord.Columns.Add("Interpretation");
        dtRecord.Columns.Add("ObservationName");
        dtRecord.AcceptChanges();

    }


    #region All Public Member Function

    public void AddRecord()
    {
        DataRow dr = dtRecord.NewRow();
        dr["LabNo"] = LabNo;
        dr["Machine"] = Machine;
        dr["Param"] = Param;
        dr["Suffix"] = Suffix;
        dr["Reading"] = Reading;
        dr["dtrun"] = dtrun;
        dr["Type"] = Type;
        dr["ParamName"] = ParamName;
        dr["Interpretation"] = Interpretation;
        dr["ObservationName"] = ObservationName;
        dtRecord.Rows.Add(dr);
        dtRecord.AcceptChanges();

    }

    public void Insert()
    {



        DataLog dl = new DataLog();
        dtRecord = dl.Read_ResultLog(dtRecord).Copy();
        dl.Write_ResultLog(dtRecord);

        if (dtRecord.Rows.Count == 0)
            return;


        try
        {


            this._objCon.Open();

            string objSQL = "insert_mac_observation_vitek";
            MySqlCommand cmd = new MySqlCommand(objSQL, _objCon);
            cmd.CommandType = CommandType.StoredProcedure;





            do
            {
                DataRow dr = dtRecord.Rows[0];
                cmd.Parameters.Add(new MySqlParameter("@_LabNo", dr["LabNo"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_MachineID", dr["Machine"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Machine_Param", dr["Param"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Suffix", dr["Suffix"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Reading", dr["Reading"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_dtrun", dr["dtrun"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Type", dr["Type"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_ParamName", dr["ParamName"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Interpretation", dr["Interpretation"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_ObservationName", dr["ObservationName"].ToString()));
                cmd.ExecuteNonQuery();
                cmd.Parameters.Clear();
                dl.Sync_Log(dr);
                dr.Delete();
                dtRecord.AcceptChanges();
            }
            while (dtRecord.Rows.Count > 0);

        }
        catch (Exception ex)
        {
            dl.GeneralLog(ex.Message);
        }
        finally
        {

            dl.Write_ResultLog(dtRecord);
            _objCon.Close();
            _objCon.Dispose();

        }

    }


    public void SyncRecord()
    {



        DataLog dl = new DataLog();
        dtRecord = dl.Read_ResultLog(dtRecord).Copy();




        if (dtRecord.Rows.Count == 0)
            return;


        try
        {


            this._objCon.Open();

            string objSQL = "insert_mac_observation_vitek";
            MySqlCommand cmd = new MySqlCommand(objSQL, _objCon);
            cmd.CommandType = CommandType.StoredProcedure;





            do
            {
                DataRow dr = dtRecord.Rows[0];
                cmd.Parameters.Add(new MySqlParameter("@_LabNo", dr["LabNo"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_MachineID", dr["Machine"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Machine_Param", dr["Param"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Suffix", dr["Suffix"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Reading", dr["Reading"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_dtrun", dr["dtrun"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Type", dr["Type"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_ParamName", dr["ParamName"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_Interpretation", dr["Interpretation"].ToString()));
                cmd.Parameters.Add(new MySqlParameter("@_ObservationName", dr["ObservationName"].ToString()));
                cmd.ExecuteNonQuery();
                cmd.Parameters.Clear();
                dl.Sync_Log(dr);
                dr.Delete();
                dtRecord.AcceptChanges();
            }
            while (dtRecord.Rows.Count > 0);


        }
        catch (Exception ex)
        {
            dl.GeneralLog(ex.Message);
        }
        finally
        {

            dl.Write_ResultLog(dtRecord);
            _objCon.Close();
            _objCon.Dispose();

        }

    }
    #endregion



}

