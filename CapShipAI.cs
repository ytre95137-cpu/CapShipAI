using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ShipTaskAI
{
    public TaskType type;
    public City sourceCity;
    public City targetCity;
    public ShipInfo enemyShip;
    public Ocean_item cargoResource;
    public Transform pointResp;
    public int[] assignedAt; // дата старта
    public bool isSellerTask => (type == TaskType.TRANSPORT || type == TaskType.TRADE || type == TaskType.SMUGGLE);
}

public class CapShipAI : MonoBehaviour
{

    public float distanceToPort;
    
    public OfficerInfo capitan { get { return myShip.shipInfo.capitanInfo; } }
    //
    GameManager GameManager = GameManager.Instance;
    public SostType caseSost;
    public SostType currSost;

    public ShipTaskAI currentTask;
    public List<Transform> MyRout;
    public Allyance myAlly;
    General myGeneral;

    [Header("Таймеры")]
    //float timeProp;
    float timeLife;
    float timeDrive;
    float lastTimeUpdate;
    float durationUpdate = 0.3f;
    float lastTimeProperty;
    int[] alarmClock;


    public Ship myShip;
    public bool WarPlayer;
    Transform OceanSc;
 

    public bool bWarShip;
    public GameObject tWarShip;

    bool spent; // истощен

    public float distanceToPlayer { get { return myShip.distanceToPlayer; } }

    public GameObject getPlayer()
    {
        return ShipManager.Instance.PlayerShip.gameObject;
    }

    public bool isWarPlayerNow { get { return AllyanceManager.Instance.GetRespect(myAlly, ShipManager.Instance.PlayerShip.raisedFlagAlly) == AllyanceManager.CityType.WAR
                || currentTask.enemyShip == ShipManager.Instance.getMyCurrentShip(); } }



    //////////////////////////////////////////////
    public void InitMyAlly(bool _new)
    {
        myShip = gameObject.GetComponent<Ship>();
        myAlly = myShip.myAlly;
        myGeneral = myAlly.getGeneral();
        myShip.capShipAI = this;
        if (OceanSc == null) OceanSc = gameObject.transform.parent;
        OnCannon();
        bWarShip = false;
        if (_new) caseSost = SostType.WAIT;
    }

    public void SwitAlly()
    {
        myAlly = myShip.myAlly;
        myGeneral = myAlly.getGeneral();
        MyRout.Clear();
    }
    ///////////////////////////////////////////////////////////


    void OnCannon() { myShip.shipInfo.usingCannons.EquipFullCannon(); }


    void SetPanel()
    {
        if (Time.timeScale == 0) return;
        if (caseSost == SostType.DIALOG) return;
        SwitchSost(GetSost(), SostType.DIALOG);
    }

    // Update is called once per frame
    void Update()
    {
        if (myShip == null || myShip.dead) return;
        if (timeLife > 1)
        {
            timeLife += Time.deltaTime;
            if (timeLife > 5)
            {
                timeLife = 0;
                Destroy_Ship(false);
            }
        }

        if (Time.time - lastTimeUpdate < durationUpdate) return;
        lastTimeUpdate = Time.time;

        if (GameManager.getGameState() == GameManager.GameState.OCEAN ||
            GameManager.getGameState() == GameManager.GameState.OCEANTORG ||
            GameManager.getGameState() == GameManager.GameState.KAUTA)
        {
            if (Time.time - lastTimeProperty > 15f) Property();


            if (caseSost == SostType.DRIVE)
            {
                timeDrive += Time.deltaTime;
                if (timeDrive > 10)
                {
                    myShip.MoovAtposition(getPlayer().transform);
                    timeDrive = 0;
                }

                //myShip.controller.checkTime();


                if (distanceToPlayer > 600)
                {
                    SwitchSost(GetSost(), SostType.GOTOPOINT);
                }

            }
            else
            {
                if (myShip.iconDistance) myShip.iconDistance.hide();
            }
            if (!spent && bWarShip && tWarShip != null)
            {
                if (caseSost == SostType.DRIVE) SwitchSost(caseSost, SostType.GOTOPOINT);

                timeDrive += Time.deltaTime;
                if (timeDrive > 10)
                {
                    myShip.MoovAtposition(tWarShip.transform);
                    timeDrive = 0;
                }

            }


            distanceToPort = GameManager.Logistic.DistToPort(gameObject);


            if (distanceToPlayer < 100f && distanceToPort > 100)
            {
                if (GetSost() == SostType.DIALOG)
                { 
                    if (distanceToPlayer < 30f && distanceToPort > 100 && Time.timeScale > 0 && WarPlayer) HelperUITime();
                }
                else
                {
                    SetPanel();
                }
            }        
            else
            {
                myShip.CF_HodShip = 1f;
                myShip.controller.stopMashine = false;

                if (GetSost() == SostType.DIALOG && currentTask.type != TaskType.HELP) SwitchSost(GetSost(), SostType.GOTOPOINT);

                if (caseSost != SostType.DRIVE && distanceToPlayer < 600 && !spent && !bWarShip)
                {
                    WarPlayer = isWarPlayerNow;
                    if (WarPlayer)
                    {                       
                        SwitchSost(caseSost, SostType.DRIVE);
                    }
                }
            }
        }
        else
        {

            myShip.CF_HodShip = 1f;
            myShip.controller.stopMashine = false;
        }


    }

    void Property()
    {
        lastTimeProperty = Time.time;
        if (myShip.Agent == null) return;
        
        if (myShip.speed < myShip.maxSpeed / 2 && Vector3.Distance(myShip.Agent.position, transform.position) < 10)
        {
            bool need = true;
            if (caseSost != SostType.GOTOPOINT) need = false;
            if (caseSost == SostType.DIALOG && !currentTask.isSellerTask) need = true;
            if (bWarShip) need = false;

            if (need)
            {
                //Debug.Log(capitan.nameNPC + " ПРОВЕРКА");
                if (MyRout.Count > 0) myShip.MoovAtposition(MyRout[0]);
                else Destroy_Ship(false);
            }

        }
    }

    void goToPoint()//после потери точки
    {

        if (transform.position.y < -10f) Destroy_Ship(false);

        if (myShip == null) return;
        if (!myShip.enabled)
        {
            myShip.enabled = true;
            myShip.Init_Agent();
        }

        if (MyRout.Count > 0)
        {
            myShip.MoovAtposition(MyRout[0]);
            SwitchSost(GetSost(), SostType.GOTOPOINT);
        }
        else
        {
            Destroy_Ship(false);
        }
    }

    void goToNextPoint()
    {
        //if (transform.position.y < -10f)Destroy_Ship (false);

        if (MyRout.Count > 0)
        {

            //FinalCity = MyRout[MyRout.Count - 1];
            MyRout.RemoveAt(0);

            if (MyRout.Count > 0)
            {
                myShip.MoovAtposition(MyRout[0]);

                SwitchSost(GetSost(), SostType.GOTOPOINT);
            }
            else
            {
                SwitchSost(GetSost(), SostType.ONFINALPOINT);
            }
        }
        else
        {
            Debug.Log("если 0");
            Destroy_Ship(false);
        }
    }

    //public Transform curPoint() { return MyRout[0]; }

    public void ready()
    {
        SwitchSost(GetSost(), SostType.ONPOINT);

    }

    ///////////////////////////////                  функциz удаления объекта                           ///////////////////////////////////////////////////////////////////////////////////////////

    void ImposibleDestroy()
    {
        Destroy_Ship(true);
        
        capitan.Exp += Random.Range(50, 500);
    }

    void Destroy_Ship(bool Imposible)
    {

        if (myShip != null) myShip.Init_Agent();

        caseSost = SostType.WAIT;


        if (currentTask != null && currentTask.isSellerTask && myShip.shipInfo.trum_list.Count > 0)
        {
            if (Imposible)
            {
                Debug.Log(currentTask.targetCity.NameCity + " +" + myShip.shipInfo.trum_list.Count + " " + currentTask.cargoResource.Name_item);
                // var t = GetComponent<Torgovlya>();
                var t2 = currentTask.targetCity.seller;
                if (currentTask.type == TaskType.TRANSPORT) t2.AddTovInMagaz(myShip.shipInfo.trum_list.GetAllItems());
                else t2.AllTovAddInMagaz(myShip.shipInfo.trum_list.GetAllItems(), myAlly);    //продажа каравана
                myShip.shipInfo.trum_list.Clear();
               
            }
        }

        if (!Imposible && capitan != null) capitan.Exp -= Random.Range(50, 100);
        currentTask = null;
        gameObject.SetActive(false);
    }



    ////////////////////////////////////                  функциz появления объекта                           ///////////////////////////////////////////////////////////////////////////////////////////



    public void resp_Ship()
    {
        var gm = GameManager.Instance;
        if ((gm.getGameState() == GameManager.GameState.OCEANBATTLE && !gm.BattleManager.fortbattle) || gm.getGameState() == GameManager.GameState.ISLAND ||
            gm.getGameState() == GameManager.GameState.FORTBATTLE || myGeneral.DontRespShip)
        {
            SwitchSost(GetSost(), SostType.WAIT);
            Destroy_Ship(true);
            return;
        }
        if (currentTask == null)
        {
            Destroy_Ship(false);
            return;
        }

        WarPlayer = isWarPlayerNow;

        transform.position = currentTask.pointResp.position;


        myShip.Init_Agent();
        gameObject.SetActive(true);
        timeLife = 2;

        //capitan.Cash += myGeneral.getCashCapitan(this);

        if (gm.getGameState() == GameManager.GameState.OCEANBATTLE && gm.BattleManager.fortbattle)
        {
            timeLife = 0;
            BuyProviant();
            SwitchSost(SostType.DRIVE, SostType.WAR);
            return;
        }

        if (currentTask.type == TaskType.HELP)
        {
            timeLife = 0;
            BuyProviant();
            SwitchSost(GetSost(), SostType.READY);
            return;
        }

        if (currentTask.isSellerTask)
        {
            //погрузка
            currentTask.targetCity.seller.GetOceanItemsUpload(currentTask.cargoResource,myShip.shipInfo);
        }
        GenerateNewRoutList(gm.Logistic);
    }

    void GenerateNewRoutList(Logistic logistic)
    {
        if (MyRout == null) MyRout = new List<Transform>();


        MyRout.AddRange(logistic.getRoutList(currentTask.pointResp.gameObject, currentTask.targetCity == null ? currentTask.enemyShip.gO : currentTask.targetCity.gameObject));


        if (MyRout.Count > 0)
        {
            BuyProviant();
            timeLife = 0;
            //Invoke("delayedStart", 4f);
            
              SwitchSost(GetSost(), SostType.READY);
          //  if (currentTask.isSellerTask || currentTask.type == TaskType.SIEGE)getMeDopShip();
          
        }
    }

    /////                     запрос у генерала дополнительных кораблей и зарплаты

    void getMeDopShip()
    {

            var caps = myGeneral.AddDopShip(this, currentTask.pointResp.gameObject, myShip.classShip);

            for (int i = 0; i < caps.Count; i++)
            {
                caps[i].MyRout.AddRange(MyRout);
                //caps[i].SwitchSost(SostType.WAIT, SostType.READY);
            }

    }

    void BuyProviant()
    {
        myShip.myWatcherHP.ChangeHPkorpus(100);
        myShip.myWatcherHP.ChangeHPparus(100);
        myShip.myWatcherHP.ChangeHPtakelag(100);
        Pripases(myAlly);
    }

    /////////////////////////////////////////////////                  состояния       //// //////////////////////////////////////////////////////////////////////////////////////////// / / / /



    public enum SostType
    {
        ANY = 0,
        READY,
        GOTOPOINT,
        ONPOINT,
        GOTOFINAL,
        ONFINALPOINT,
        WAIT,
        WAR,
        DIALOG,
        DRIVE,
        BUSY
    }



    public void SwitchSost(SostType curr_Sost, SostType _caseSost)
    {
        if (!enabled) return;

        currSost = curr_Sost;
        caseSost = _caseSost;
        if (currSost == SostType.DRIVE) myShip.DeadIcons();

        switch (caseSost)
        {

            case SostType.WAIT:

                break;

            case SostType.BUSY:

                break;

            case SostType.READY://
                                //Debug.Log ("реди из"+ currSost);
                switch (currSost)
                {
                    case SostType.ANY:

                        goToPoint();
                        break;
                    case SostType.BUSY:
                        CheckPripases();
                        goToPoint();
                        break;
                    case SostType.WAIT:

                        goToNextPoint();
                        break;
                    case SostType.ONPOINT:

                        goToNextPoint();
                        break;
                    case SostType.ONFINALPOINT:

                        goToNextPoint();
                        break;
                    case SostType.GOTOPOINT:

                        goToNextPoint();
                        break;

                }
                break;



            case SostType.GOTOPOINT://

                switch (currSost)
                {
                    case SostType.DIALOG:
                        setParentTransform(OceanSc);
                        if (currentTask != null && currentTask.type != TaskType.HELP)
                        {
                            myGeneral.DelHELPBattleShip();
                        }
                        break;

                }
                break;



            case SostType.DIALOG://

                setParentTransform(GameManager.GameUnit.Battle);

                if (!WarPlayer && currentTask.isSellerTask)
                {

                    //myShip.controller.stopMashine = true;
                    //ShipManager.Instance.DownSpeed();
                }

                if (WarPlayer && !currentTask.isSellerTask && currSost == SostType.DRIVE)
                {
                    myGeneral.AddHELPBattleShip();
                    EventManager.TriggerEvent("Avral");
                    //Invoke("HelperUITime", 0.7f);
                }
                break;



            case SostType.WAR://

                Debug.Log(capitan.nameNPC + " war");
                switch (currSost)
                {
                    case SostType.DRIVE:
                        if (!myGeneral.DontRespShip)
                        {
                            setParentTransform(GameManager.GameUnit.Battle);
                            sborToWar();
                        }
                        break;
                }

                break;



            case SostType.ONPOINT://

                switch (currSost)
                {
                    case SostType.GOTOPOINT:
                        Pripases(null);
                        Invoke("goToNextPoint", 3f);
                        break;

                    case SostType.ONFINALPOINT:
                        SwitchSost(GetSost(), SostType.WAIT);
                        break;
                }

                break;




            case SostType.GOTOFINAL://

                switch (currSost)
                {
                    case SostType.WAR:
                        Transform fp = MyRout[MyRout.Count - 1];
                        MyRout.Clear(); MyRout.Add(fp);
                        goToNextPoint();
                        break;
                    case SostType.WAIT:

                        break;
                    case SostType.ONPOINT:
                        break;
                }
                break;



            case SostType.DRIVE://


                break;



            case SostType.ONFINALPOINT://
                switch (currSost)
                {
                    case SostType.ANY:
                        ImposibleDestroy();
                        SwitchSost(GetSost(), SostType.WAIT);
                        return;
                }
                //Transform tar = myAlly.GetCityOrePlayer().GetComponent<Transform>();
                //transform.position = tar.transform.position;
                capitan.Cash += myGeneral.getCashCapitan(this);
                ImposibleDestroy();
                //SwitchSost(GetSost(), SostType.WAIT);
                //GenerateNewRoutList(tar.gameObject);

                break;



            case SostType.ANY:

                if (currSost == SostType.ONFINALPOINT || currSost == SostType.GOTOFINAL
                || currSost == SostType.ONPOINT || currSost == SostType.GOTOPOINT
                || currSost == SostType.READY || currSost == SostType.WAIT)
                {
                    myShip.Init_Agent();
                    SavedTime();
                    myShip.enabled = false;
                    break;
                }

                switch (currSost)
                {
                    case SostType.ANY:
                        SetPositionElapsedTime();
                        goToPoint();
                        break;
                    case SostType.DIALOG:
                        Debug.Log(capitan.nameNPC + " sborToWar");
                        if (!myGeneral.DontRespShip) sborToWar();
                        break;
                    case SostType.DRIVE:
                        Debug.Log(capitan.nameNPC + " sborToWar");
                        //  myGeneral.AddMyBattleShip();
                        if (!myGeneral.DontRespShip) sborToWar();
                        break;
                    case SostType.WAR:
                        // Debug.Log(capitan.nameNPC + " any");
                        AtWar();

                        break;
                }
                break;


            default:
                Debug.Log("Ошибка");
                break;
        }
    }


    public SostType GetSost()
    {

        return caseSost;
    }

    void HelperUITime()
    {
        GameManager.DateManager.Play();
        if (distanceToPlayer < 30f && distanceToPort > 100)
        {
            GameManager.HUD.pStartBattle.Init(myAlly.name_Allyance);
        }
    }

    void delayedStart()
    {
        SwitchSost(GetSost(), SostType.READY);
    }

    void sborToWar()
    {
        if (GameManager.LoadingScence) return;
        //if (task_current != General.TaskType.HELP)
        //{
        //    var caps = myGeneral.AddDopBattleShip(this, gameObject);
        //    for (int i = 0; i < caps.Count; i++)
        //    {
        //        caps[i].MyRout.AddRange(MyRout);
        //        caps[i].SwitchSost(SostType.DIALOG, SostType.ANY);
        //    }
        //}
        myShip.GoToWar();
        SwitchSost(GetSost(), SostType.WAR);
        GameManager.BattleManager.InitNewShipMob(gameObject);

    }

    void AtWar()
    {
        GetComponent<Bocman>().enabled = false;
        myShip.AtWar();
        SwitchSost(GetSost(), SostType.GOTOFINAL);
        setParentTransform(OceanSc);
    }

    public void setParentTransform(Transform _transform)
    {

        gameObject.transform.SetParent(_transform);
    }








    //расчет времени
    void SavedTime()
    {
        if (currentTask == null) return;
        if (currentTask.type == TaskType.SIEGE)
        {
            City city = currentTask.targetCity;
            if (city != null && city.myAlly.pc)
            {
                alarmClock = GameManager.DateManager.getDate;
                int[] Clock = new int[5];
                float dist = Vector3.Distance(transform.position, MyRout[0].position) + 200;
                for (int i = 1; i < MyRout.Count; i++)
                {
                    dist += Vector3.Distance(MyRout[i - 1].position, MyRout[i].position);
                }
                // dist *= 10;
                // dist = dist / myShip.maxSpeed;
                Clock[0] = alarmClock[0];
                Clock[3] = alarmClock[3];
                Clock[2] = alarmClock[2];
                Clock[1] = alarmClock[1];
                Clock[4] = alarmClock[4] + 10 + (int)(dist / 60);
                if (Clock[4] >= 60)
                {
                    int hr = Clock[4] / 60;
                    Clock[4] = Clock[4] - (60 * hr);
                    Clock[3] = alarmClock[3] + hr;
                    if (Clock[3] >= 24)
                    {
                        int d = Clock[3] / 24;
                        Clock[3] = Clock[3] - (24 * d);
                        Clock[2] = alarmClock[2] + d;
                        if (Clock[2] >= 30)
                        {
                            int m = Clock[2] / 30;
                            Clock[2] = Clock[2] - (30 * m);
                            Clock[1] = alarmClock[1] + m;
                        }
                    }
                }


                city.SetAlarmClock(myShip.shipInfo, Clock, myAlly);
            }
        }
    }

    void SetPositionElapsedTime()
    {

        if (MyRout != null && MyRout.Count > 0 && alarmClock != null && alarmClock.Length > 0)
        {

            float distrez = myShip.maxSpeed * CounSecond - Vector3.Distance(transform.position, MyRout[0].position);
            if (distrez < 200)
            {
                return;
            }
            List<Transform> rem = new();
            for (int i = 1; i < MyRout.Count; i++)
            {

                distrez -= Vector3.Distance(MyRout[i - 1].position, MyRout[i].position);
                if (distrez < 200) // дошли до
                {
                    if (i == MyRout.Count - 1)
                    {
                        transform.position = MyRout[i].position;
                        MyRout.Clear();
                        SwitchSost(SostType.ONFINALPOINT, SostType.ONFINALPOINT);
                    }
                    else
                    {
                        RemoveMyRoutPoints(rem);
                        transform.position = MyRout[0].position;
                    }
                }
                else // прошли
                {
                    rem.Add(MyRout[i]);
                }
            }

        }
    }

    void RemoveMyRoutPoints(List<Transform> rem)
    {

        foreach (var item in rem)
        {
            MyRout.Remove(item);
        }
    }

    int CounSecond
    {
        get
        {
            int x = 0;
            int[] Clock = GameManager.DateManager.getDate;

            int cf = 31104000;
            x = x + (Clock[0] - alarmClock[0]) * cf;
            cf = 2592000;
            x = x + (Clock[1] - alarmClock[1]) * cf;
            cf = 86400;
            x = x + (Clock[2] - alarmClock[2]) * cf;
            cf = 3600;
            x = x + (Clock[3] - alarmClock[3]) * cf;
            cf = 60;
            x = x + (Clock[4] - alarmClock[4]) * cf;

            return x;
        }
    }

    // ////////////





    void CheckPripases()
    {
        bool need = false;
        if (myShip.myTrum.pripas.count < (myShip.myTrum.maxPripas * myShip.classShip) / 2) need = true;
        if (myShip.myWatcherHP.getAllHP() < 90) need = true;
        if (myShip.myTrum.maxCommand * myShip.classShip / 1.5 > myShip.myTrum.command) need = true;
        
        if (need)
        {
            if (MyRout.Count > 0)
            {
                if (MyRout[0] == null) MyRout.RemoveAt(0);

                if (MyRout[0].GetComponent<City>() == null ||
                    AllyanceManager.Instance.GetRespect(myAlly, MyRout[0].GetComponent<City>().myAlly) == AllyanceManager.CityType.WAR)
                {
                    var g = AllyanceManager.Instance.getPripasesCity(myAlly, myShip);
                    if (g != null) MyRout.Insert(0, g.transform);
                }
            }
            else
            {
                Destroy_Ship(true); return;
            }
        }
        spent = need;
    }
    void Pripases(Allyance ally_)
    {
        if (MyRout[0] == null) MyRout.RemoveAt(0);
        if (MyRout.Count == 0) return;
        if (ally_ == null)
        {
            if (MyRout[0].GetComponent<City>() == null) return;
            ally_ = MyRout[0].GetComponent<City>().myAlly;
        }
        if (ally_ == null) return;
        var wh = myShip.myWatcherHP;
        if (wh.getAllHP() < 90)
        {
            float Prp = wh.getPriceRepairParus(1);
            if (capitan.Cash >= Prp)
            {
                wh.RepairParus();
                ally_.AddGoldInAlly(Prp);
                capitan.Cash -= Prp;
            }
            Prp = wh.getPriceRepairKorpus(1);
            if (capitan.Cash >= Prp)
            {
                wh.RepairKorpus();
                ally_.AddGoldInAlly(Prp);
                capitan.Cash -= Prp;
            }
            Prp = wh.getPriceRepairTakelag(1);
            if (capitan.Cash >= Prp)
            {
                wh.RepairTakelag();
                ally_.AddGoldInAlly(Prp);
                capitan.Cash -= Prp;
            }
        }  //починка за деньги
           //припасы
        var inf = myShip.shipInfo;
        if (inf.prip < inf.maxPripas)
        {
            var x = (inf.maxPripas - inf.prip) * 5;
            if (capitan.Cash >= x)
            {
                inf.prip += x;
                ally_.AddGoldInAlly(x);
                capitan.Cash -= x;
            }
        }
        if (MyRout.Count == 0) return;
        if (MyRout[0] == null) MyRout.RemoveAt(0);
        var city = MyRout[0].GetComponent<City>();
        if (inf.maxCommand > inf.CountCrew)
        {
            string nCity = city == null ? "Тортуга" : city.NameCity;
            UnitInfo unit = myAlly.CreateNewSoldar(nCity);
            inf.AddCrewMember(unit, inf.maxCommand - inf.CountCrew);
        }
        var usingCannon = myShip.shipInfo.usingCannons;
        if (usingCannon.TotalBalls < usingCannon.maxCannonball)
        {
            int stBall = usingCannon.TotalBalls;
            usingCannon.Add_BallOfType((usingCannon.maxCannonball - stBall) / 2, Random.Range(0, 4));
            usingCannon.Add_BallOfType((usingCannon.maxCannonball - stBall) / 2, Random.Range(0, 4));
            ally_.AddGoldInAlly(usingCannon.maxCannonball - stBall);
            capitan.Cash -= (usingCannon.maxCannonball - stBall);
        }
        if (usingCannon.gunpowder < usingCannon.maxCannonball)
        {
            int stBall = usingCannon.gunpowder;
            usingCannon.gunpowder = usingCannon.maxCannonball;
            ally_.AddGoldInAlly(usingCannon.maxCannonball - stBall);
            capitan.Cash -= (usingCannon.maxCannonball - stBall);
        }

        if (myShip.myTrum.Trum_list.Count > 0 && !currentTask.isSellerTask)
        {
            if (city == null) MyRout[1].GetComponent<Torgovlya>().AllTovAddInMagaz(myShip.myTrum.Trum_list.GetAllItems(), myAlly);
            else city.seller.AllTovAddInMagaz(myShip.myTrum.Trum_list.GetAllItems(), myAlly);
            myShip.myTrum.Trum_list.Clear();
        }
        spent = false;
    }


    private void OnDisable()
    {

    }
}
