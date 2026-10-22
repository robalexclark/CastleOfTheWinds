// Ghidra-generated pseudocode, not original source. SHA256 a056ac0947c967a26e6c5ece67893b7f6562611ef08736f87ab1d96c2d05da2e
// Entry 1030:030c; signature and types are provisional.
// Calls: [USER::GETCLIENTRECT, FUN_1048_4fd4, GDI::SETTEXTCOLOR, USER::TABBEDTEXTOUT, USER::BEGINPAINT, FUN_1068_05b8, FUN_1048_0000, USER::ENDPAINT]
// Callers: [STATUSWNDPROC]

void __cdecl16far FUN_1030_030c(void)

{
  char *pcVar1;
  char cVar2;
  int iVar3;
  uint uVar4;
  int iVar5;
  undefined2 uVar6;
  uint uVar7;
  int unaff_BP;
  char *unaff_SI;
  undefined2 unaff_CS;
  undefined2 uVar8;
  undefined2 unaff_SS;
  int iVar9;
  int iVar10;
  char *pcVar11;
  char *pcVar12;
  char local_82 [80];
  char *local_32 [3];
  uint local_2c;
  uint local_28;
  undefined1 local_12 [4];
  int local_e;
  int local_a;
  int local_8;
  int local_6;
  undefined2 uStack_4;
  int iStack_2;
  
  iStack_2 = unaff_BP + 1;
  uStack_4 = 0x10d8;
  pcVar12 = DAT_10d8_4cf0;
  GETCLIENTRECT(unaff_CS,local_12,unaff_SS);
  local_a = -((DAT_10d8_4238 * 0x18 >> 1) - local_e);
  local_8 = -((DAT_10d8_4238 * 0xf >> 1) - local_e);
  iVar3 = BEGINPAINT(0x32f0,local_32,unaff_SS,DAT_10d8_4cf0);
  if (iVar3 != 0) {
    uVar4 = local_2c / DAT_10d8_423a;
    local_6 = (local_28 / DAT_10d8_423a - 4 & -(uint)(local_28 / DAT_10d8_423a + 1 < 5)) + 5;
    if ((int)uVar4 < local_6) {
      do {
        uVar8 = 0x32f0;
        cVar2 = *(char *)(DAT_10d8_4258 + uVar4 + 0x276);
        if (cVar2 == '\0') {
          iVar3 = FUN_1068_05b8(0x20,DAT_10d8_040c);
          if ((iVar3 == 0) && (iVar3 = FUN_1068_05b8(0x20,DAT_10d8_040e), iVar3 == 0)) {
            if ((DAT_10d8_4e02 < DAT_10d8_4e04 / 5) || (DAT_10d8_4e02 < 6)) {
              uVar8 = 0xff;
              goto LAB_1030_0402;
            }
          }
          else {
            uVar8 = 0xff00;
LAB_1030_0402:
            SETTEXTCOLOR(0x1068,uVar8,0);
          }
          unaff_SI = local_82;
          pcVar12 = (char *)0x2;
          pcVar11 = (char *)s__castle2_hlp_10d8_012e + 5;
          iVar3 = DAT_10d8_4e04;
          iVar10 = DAT_10d8_4e02;
LAB_1030_04dd:
          iVar5 = 0;
          iVar9 = 0;
LAB_1030_04de:
          uVar8 = 0x1048;
          FUN_1048_4fd4(iVar5,iVar9,iVar3,iVar10,pcVar11,pcVar12,unaff_SI);
        }
        else {
          if (cVar2 == '\x01') {
            pcVar11 = local_82;
            iVar3 = DAT_10d8_4e08;
            iVar10 = 2;
            goto LAB_1030_04dd;
          }
          if (cVar2 == '\x02') {
            pcVar11 = local_82;
            iVar3 = (int)(10000 / (ulong)DAT_10d8_4e1e);
            iVar10 = 0x66;
            goto LAB_1030_04dd;
          }
          if (cVar2 == '\x03') {
            pcVar11 = local_82;
            iVar10 = 0x65;
            iVar3 = 0x13f;
            iVar9 = (uint)DAT_10d8_4d5a * 10 + (uint)DAT_10d8_4d5b;
            iVar5 = (uint)DAT_10d8_4d5c * 5 + (uint)DAT_10d8_4d5d;
            goto LAB_1030_04de;
          }
          if (cVar2 == '\x04') {
            if (DAT_10d8_0096 == 0) {
              uVar6 = 0x345;
            }
            else {
              if (DAT_10d8_0096 != 1) {
                pcVar11 = local_82;
                iVar3 = 0;
                iVar10 = 3;
                goto LAB_1030_04dd;
              }
              uVar6 = 0x346;
            }
            uVar8 = 0x1048;
            FUN_1048_0000(local_82,uVar6);
          }
        }
        uVar7 = 0xffff;
        pcVar12 = local_82;
        do {
          if (uVar7 == 0) break;
          uVar7 = uVar7 - 1;
          pcVar1 = pcVar12;
          pcVar12 = pcVar12 + 1;
        } while (*pcVar1 != '\0');
        unaff_SI = local_32[0];
        TABBEDTEXTOUT(uVar8,0,&local_a,unaff_SS,2,~uVar7 - 1,local_82,unaff_SS,DAT_10d8_423a * uVar4
                      ,DAT_10d8_4238 >> 1);
        pcVar12 = local_32[0];
        SETTEXTCOLOR(0x32f0,0,0);
        uVar4 = uVar4 + 1;
      } while ((int)uVar4 < local_6);
    }
    ENDPAINT(0x32f0,local_32,unaff_SS);
  }
  return;
}


